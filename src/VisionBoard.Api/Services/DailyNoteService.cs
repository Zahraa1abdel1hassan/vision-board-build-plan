using Microsoft.EntityFrameworkCore;
using VisionBoard.Api.Data;
using VisionBoard.Api.DTOs;
using VisionBoard.Api.Entities;
using VisionBoard.Api.Middleware;

namespace VisionBoard.Api.Services;

/// <summary>One private note per notebook and day, shown in the Log.</summary>
public interface IDailyNoteService
{
    Task<List<DailyNoteResponse>> ListAsync(Guid userId, Guid boardId, CancellationToken ct);
    /// <summary>Replaces the note of that day. Empty text removes it.</summary>
    Task SaveAsync(Guid userId, Guid boardId, DateOnly date, string? text, CancellationToken ct);
}

public class DailyNoteService(AppDbContext db, TimeProvider clock) : IDailyNoteService
{
    public async Task<List<DailyNoteResponse>> ListAsync(Guid userId, Guid boardId, CancellationToken ct)
    {
        await EnsureOwnedAsync(userId, boardId, ct);
        return await db.DailyNotes.Where(n => n.BoardId == boardId).OrderByDescending(n => n.UserLocalDate)
            .Select(n => new DailyNoteResponse(n.UserLocalDate, n.Text)).ToListAsync(ct);
    }

    public async Task SaveAsync(Guid userId, Guid boardId, DateOnly date, string? text, CancellationToken ct)
    {
        await EnsureOwnedAsync(userId, boardId, ct);
        if (date > (await UserCalendar.OfAsync(db, userId, ct)).DateAt(clock.GetUtcNow()))
            throw ApiException.Invalid("future_date", "Notes cannot be written for days to come.");

        var existing = db.DailyNotes.Where(n => n.BoardId == boardId && n.UserLocalDate == date);
        if (BoardMapping.Clean(text) is not { } clean)
        {
            await existing.ExecuteDeleteAsync(ct);
            return;
        }

        if (await UpdateAsync() > 0) return;
        db.DailyNotes.Add(new DailyNote { BoardId = boardId, UserLocalDate = date, Text = clean });
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            await UpdateAsync(); // Another request created it in the meantime. The latest text wins.
        }

        Task<int> UpdateAsync() => existing.ExecuteUpdateAsync(set => set.SetProperty(n => n.Text, clean), ct);
    }

    private async Task EnsureOwnedAsync(Guid userId, Guid boardId, CancellationToken ct)
    {
        if (!await db.Boards.AnyAsync(b => b.Id == boardId && b.UserId == userId, ct))
            throw ApiException.NotFound();
    }
}
