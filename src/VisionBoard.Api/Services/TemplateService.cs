using Microsoft.EntityFrameworkCore;
using VisionBoard.Api.Data;
using VisionBoard.Api.DTOs;
using VisionBoard.Api.Entities;
using VisionBoard.Api.Middleware;

namespace VisionBoard.Api.Services;

/// <summary>What users can do with published templates: browse, preview and apply.</summary>
public interface ITemplateService
{
    Task<List<TemplateCategoryResponse>> ListCategoriesAsync(string language, CancellationToken ct);
    Task<List<TemplateSummary>> ListAsync(TemplateQuery query, CancellationToken ct);
    Task<TemplatePreview> PreviewAsync(Guid templateId, string language, CancellationToken ct);
    Task<Guid> ApplyAsync(Guid userId, Guid templateId, ApplyTemplateRequest request, CancellationToken ct);
}

public class TemplateService(AppDbContext db, IPhotoService photos, TimeProvider clock) : ITemplateService
{
    /// <summary>The newest published version of every published template.</summary>
    private IQueryable<TemplateVersion> CurrentVersions => db.TemplateVersions.Where(v =>
        v.PublishedAtUtc != null && v.Template.IsPublished
        && !v.Template.Versions.Any(newer => newer.PublishedAtUtc != null && newer.Number > v.Number));

    public async Task<List<TemplateCategoryResponse>> ListCategoriesAsync(string language, CancellationToken ct)
    {
        var categories = await db.TemplateCategories.AsNoTracking().OrderBy(c => c.SortOrder).ToListAsync(ct);
        return [.. categories.Select(c => new TemplateCategoryResponse(c.Key, c.Name.In(language)))];
    }

    public async Task<List<TemplateSummary>> ListAsync(TemplateQuery query, CancellationToken ct)
    {
        var versions = CurrentVersions.Where(v => v.Translations.Any(t => t.Language == query.Language));
        if (!string.IsNullOrWhiteSpace(query.Category))
            versions = versions.Where(v => v.Template.Category.Key == query.Category);
        if (query.Featured is { } featured)
            versions = versions.Where(v => v.Template.IsFeatured == featured);

        var rows = await versions.OrderBy(v => v.Template.SortOrder).ThenBy(v => v.Template.Key)
            .Select(v => new
            {
                v.Template.Id,
                v.Template.Key,
                v.Template.ImageKey,
                v.Template.IsFeatured,
                CategoryKey = v.Template.Category.Key,
                CategoryName = v.Template.Category.Name,
                Text = v.Translations.Single(t => t.Language == query.Language),
                Languages = v.Translations.OrderBy(t => t.Language).Select(t => t.Language).ToList(),
                Goals = v.Goals.Count,
                Stages = v.Goals.SelectMany(g => g.Stages).Count(),
                Tasks = v.Goals.SelectMany(g => g.Stages).SelectMany(s => s.Tasks).Count(),
            })
            .AsNoTracking().ToListAsync(ct);

        // Matched here because the gallery is small and SQL cannot compare Arabic letter variants.
        if (BoardMapping.Clean(query.Search) is { } search)
            rows = [.. rows.Where(r =>
                SearchText.Matches(r.Text.Name, search) || SearchText.Matches(r.Text.Summary, search))];

        return [.. rows.Select(r => new TemplateSummary(
            r.Id, r.Key, r.CategoryKey, r.CategoryName.In(query.Language), r.ImageKey, r.IsFeatured,
            r.Text.Name, r.Text.Summary, r.Languages, r.Goals, r.Stages, r.Tasks))];
    }

    public async Task<TemplatePreview> PreviewAsync(Guid templateId, string language, CancellationToken ct)
    {
        var version = await WithContent(CurrentVersions).Include(v => v.Template.Category)
            .SingleOrDefaultAsync(v => v.TemplateId == templateId, ct) ?? throw ApiException.NotFound();
        var text = TranslationOf(version, language);
        return new TemplatePreview(
            version.TemplateId, version.Template.Key, version.Template.Category.Key, version.Template.ImageKey,
            version.Template.IsFeatured, version.Id, version.Number, language,
            [.. version.Translations.Select(t => t.Language).Order()], text.Name, text.Summary,
            version.ToDraft(language));
    }

    public async Task<Guid> ApplyAsync(
        Guid userId, Guid templateId, ApplyTemplateRequest request, CancellationToken ct)
    {
        var version = await WithContent(db.TemplateVersions).SingleOrDefaultAsync(v =>
            v.Id == request.VersionId && v.TemplateId == templateId
            && v.PublishedAtUtc != null && v.Template.IsPublished, ct) ?? throw ApiException.NotFound();
        TranslationOf(version, request.Language);

        var content = request.Content ?? version.ToDraft(request.Language);
        await photos.EnsureOwnedAsync(userId, content.Goals.Select(g => g.PhotoId), ct);

        var now = clock.GetUtcNow();
        // Everything below is written completely or not at all. The lock makes simultaneous requests for
        // the same board take turns; otherwise each would add its own set of goals.
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var board = await db.Boards
            .FromSql($"SELECT * FROM Boards WITH (UPDLOCK, HOLDLOCK) WHERE UserId = {userId} AND Year = {request.Year}")
            .Include(b => b.Goals).SingleOrDefaultAsync(ct);
        if (board is null)
        {
            board = new Board { UserId = userId, Year = request.Year, Title = "", CreatedAtUtc = now };
            db.Boards.Add(board);
        }
        else if (!request.ReplaceExisting)
        {
            throw BoardService.YearTaken();
        }

        // Archived rather than deleted, so completion history survives a replacement.
        foreach (var goal in board.Goals) goal.IsArchived = true;
        var firstOrder = board.Goals.Select(g => g.SortOrder + 1).DefaultIfEmpty(0).Max();
        board.Goals.AddRange(content.Goals.Select((g, i) => g.ToGoal(firstOrder + i)));
        board.Apply(content);
        board.IsActive = true;
        board.UpdatedAtUtc = now;

        try
        {
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            throw BoardService.YearTaken();
        }
        return board.Id;
    }

    private static IQueryable<TemplateVersion> WithContent(IQueryable<TemplateVersion> versions) =>
        versions.AsNoTracking().AsSplitQuery().Include(v => v.Translations)
            .Include(v => v.Goals).ThenInclude(g => g.Stages).ThenInclude(s => s.Tasks);

    private static TemplateTranslation TranslationOf(TemplateVersion version, string language) =>
        version.Translations.SingleOrDefault(t => t.Language == language)
        ?? throw ApiException.Invalid("language_unavailable", "The template is not available in this language.");
}
