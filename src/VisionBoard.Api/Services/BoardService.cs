using Microsoft.EntityFrameworkCore;
using VisionBoard.Api.Data;
using VisionBoard.Api.DTOs;
using VisionBoard.Api.Entities;
using VisionBoard.Api.Middleware;

namespace VisionBoard.Api.Services;

public interface IBoardService
{
    Task<List<BoardSummary>> ListAsync(Guid userId, CancellationToken ct);
    Task<BoardResponse> GetAsync(Guid userId, Guid boardId, bool includeArchived, CancellationToken ct);
    Task<BoardResponse> CreateAsync(Guid userId, SaveBoardRequest request, CancellationToken ct);
    Task<BoardResponse> UpdateAsync(Guid userId, Guid boardId, SaveBoardRequest request, CancellationToken ct);
    Task DeactivateAsync(Guid userId, Guid boardId, CancellationToken ct);
}

public class BoardService(AppDbContext db, TimeProvider clock) : IBoardService
{
    public static ApiException YearTaken() =>
        ApiException.Conflict("board_year_exists", "You already have a board for this year.");

    public Task<List<BoardSummary>> ListAsync(Guid userId, CancellationToken ct) =>
        db.Boards.Where(b => b.UserId == userId).OrderByDescending(b => b.Year)
            .Select(b => new BoardSummary(b.Id, b.Year, b.Title, b.Subtitle, b.IsActive, b.UpdatedAtUtc))
            .ToListAsync(ct);

    public async Task<BoardResponse> GetAsync(Guid userId, Guid boardId, bool includeArchived, CancellationToken ct)
    {
        var board = await db.Boards.AsNoTracking().AsSplitQuery()
            .Include(b => b.Goals.Where(g => includeArchived || !g.IsArchived))
            .ThenInclude(g => g.Stages.Where(s => includeArchived || !s.IsArchived))
            .ThenInclude(s => s.Tasks.Where(t => includeArchived || !t.IsArchived))
            .SingleOrDefaultAsync(b => b.Id == boardId && b.UserId == userId, ct);
        if (board is null) throw ApiException.NotFound();

        var completions = (await db.Completions.Where(c => c.Task.Stage.Goal.BoardId == boardId)
            .Select(c => new CompletionFact(c.Task.Stage.GoalId, c.TaskId, c.UserLocalDate, c.Amount))
            .ToListAsync(ct)).ToLookup(c => c.GoalId);
        var weekStart = (await UserCalendar.OfAsync(db, userId, ct)).WeekStart;
        return BoardResponse.From(board, clock.GetUtcNow(),
            goal => ProgressCalculator.Of(goal, board.Year, [.. completions[goal.Id]], weekStart));
    }

    public async Task<BoardResponse> CreateAsync(Guid userId, SaveBoardRequest request, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var board = new Board { UserId = userId, Title = "", CreatedAtUtc = now, UpdatedAtUtc = now };
        board.Apply(request);
        db.Boards.Add(board);
        await SaveAsync(ct);
        return await GetAsync(userId, board.Id, includeArchived: false, ct);
    }

    public async Task<BoardResponse> UpdateAsync(
        Guid userId, Guid boardId, SaveBoardRequest request, CancellationToken ct)
    {
        var board = await FindAsync(userId, boardId, ct);
        board.Apply(request);
        board.UpdatedAtUtc = clock.GetUtcNow();
        await SaveAsync(ct);
        return await GetAsync(userId, boardId, includeArchived: false, ct);
    }

    public async Task DeactivateAsync(Guid userId, Guid boardId, CancellationToken ct)
    {
        var board = await FindAsync(userId, boardId, ct);
        board.IsActive = false;
        board.UpdatedAtUtc = clock.GetUtcNow();
        await db.SaveChangesAsync(ct);
    }

    private async Task<Board> FindAsync(Guid userId, Guid boardId, CancellationToken ct) =>
        await db.Boards.SingleOrDefaultAsync(b => b.Id == boardId && b.UserId == userId, ct)
        ?? throw ApiException.NotFound();

    private async Task SaveAsync(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            throw YearTaken();
        }
    }
}
