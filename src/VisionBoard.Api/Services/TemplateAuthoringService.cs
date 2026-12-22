using Microsoft.EntityFrameworkCore;
using VisionBoard.Api.Data;
using VisionBoard.Api.DTOs;
using VisionBoard.Api.Entities;
using VisionBoard.Api.Middleware;

namespace VisionBoard.Api.Services;

/// <summary>
/// Creates and versions templates. The admin panel exposes this in Phase 6. A published version is
/// never modified: further edits go to a new draft.
/// </summary>
public interface ITemplateAuthoringService
{
    Task<Guid> CreateAsync(
        string key, string categoryKey, string imageKey, TemplateContent content, CancellationToken ct);

    /// <summary>Replaces the current draft, or starts one after the last published version.</summary>
    Task<int> SaveDraftAsync(Guid templateId, TemplateContent content, CancellationToken ct);

    /// <summary>Publishes the draft and lists the template in the gallery.</summary>
    Task PublishAsync(Guid templateId, CancellationToken ct);

    /// <summary>Hides the template from users. Boards made from it are unaffected.</summary>
    Task UnpublishAsync(Guid templateId, CancellationToken ct);
}

public class TemplateAuthoringService(AppDbContext db, TimeProvider clock) : ITemplateAuthoringService
{
    public async Task<Guid> CreateAsync(
        string key, string categoryKey, string imageKey, TemplateContent content, CancellationToken ct)
    {
        EnsureComplete(content);
        var category = await db.TemplateCategories.SingleOrDefaultAsync(c => c.Key == categoryKey, ct)
            ?? throw ApiException.Invalid("category_not_found", "The category does not exist.");
        var now = clock.GetUtcNow();
        var template = new Template
        {
            Key = key,
            Category = category,
            ImageKey = imageKey,
            SortOrder = await db.Templates.MaxAsync(t => (int?)t.SortOrder, ct) + 1 ?? 0,
            CreatedAtUtc = now,
            Versions = [content.ToVersion(1, now)],
        };
        db.Templates.Add(template);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            throw ApiException.Conflict("template_key_exists", "A template with this key already exists.");
        }
        return template.Id;
    }

    public async Task<int> SaveDraftAsync(Guid templateId, TemplateContent content, CancellationToken ct)
    {
        EnsureComplete(content);
        var latest = await LatestAsync(templateId, ct);
        var isDraft = latest.PublishedAtUtc is null;
        var version = content.ToVersion(isDraft ? latest.Number : latest.Number + 1, clock.GetUtcNow());
        version.TemplateId = templateId;

        // The old draft must be gone before its number is reused, so this takes two statements.
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        if (isDraft)
        {
            db.TemplateVersions.Remove(latest);
            await db.SaveChangesAsync(ct);
        }
        db.TemplateVersions.Add(version);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return version.Number;
    }

    public async Task PublishAsync(Guid templateId, CancellationToken ct)
    {
        var latest = await LatestAsync(templateId, ct);
        latest.PublishedAtUtc ??= clock.GetUtcNow();
        latest.Template.IsPublished = true;
        await db.SaveChangesAsync(ct);
    }

    public async Task UnpublishAsync(Guid templateId, CancellationToken ct)
    {
        (await LatestAsync(templateId, ct)).Template.IsPublished = false;
        await db.SaveChangesAsync(ct);
    }

    private async Task<TemplateVersion> LatestAsync(Guid templateId, CancellationToken ct) =>
        await db.TemplateVersions.Include(v => v.Template).Where(v => v.TemplateId == templateId)
            .OrderByDescending(v => v.Number).FirstOrDefaultAsync(ct) ?? throw ApiException.NotFound();

    private static void EnsureComplete(TemplateContent content)
    {
        var problems = content.FindProblems();
        if (problems.Count > 0)
            throw ApiException.Invalid("template_incomplete", string.Join(" ", problems.Take(5)));
    }
}
