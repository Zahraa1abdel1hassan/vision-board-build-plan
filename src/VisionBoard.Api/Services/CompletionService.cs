using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using VisionBoard.Api.Data;
using VisionBoard.Api.DTOs;
using VisionBoard.Api.Entities;
using VisionBoard.Api.Middleware;

namespace VisionBoard.Api.Services;

/// <summary>Today's tasks, completing and undoing them, and the history.</summary>
public interface ICompletionService
{
    Task<TodayResponse> TodayAsync(Guid userId, Guid boardId, CancellationToken ct);
    Task<List<CompletionResponse>> ListAsync(
        Guid userId, Guid boardId, DateOnly? from, DateOnly? to, CancellationToken ct);
    Task<CompletionResponse> CreateAsync(
        Guid userId, Guid taskId, CompleteTaskRequest request, CancellationToken ct);
    Task<CompletionResponse> UpdateAsync(
        Guid userId, Guid completionId, SaveCompletionRequest request, CancellationToken ct);
    Task DeleteAsync(Guid userId, Guid completionId, CancellationToken ct);
}

public class CompletionService(AppDbContext db, TimeProvider clock) : ICompletionService
{
    private static readonly Expression<Func<Completion, CompletionResponse>> ToResponse = c =>
        new CompletionResponse(
            c.Id, c.TaskId, c.TaskTitle, c.Task.Stage.GoalId, c.Task.Stage.Goal.Title, c.Task.Stage.Goal.Unit,
            c.DurationMinutes, c.CompletedAtUtc, c.UserLocalDate, c.Amount, c.Note);
    private static readonly Func<Completion, CompletionResponse> Map = ToResponse.Compile();

    public async Task<TodayResponse> TodayAsync(Guid userId, Guid boardId, CancellationToken ct)
    {
        var board = await db.Boards.AsNoTracking().AsSplitQuery()
            .Include(b => b.Goals.Where(g => !g.IsArchived))
            .ThenInclude(g => g.Stages.Where(s => !s.IsArchived))
            .ThenInclude(s => s.Tasks.Where(t => !t.IsArchived))
            .SingleOrDefaultAsync(b => b.Id == boardId && b.UserId == userId, ct) ?? throw ApiException.NotFound();
        var calendar = await UserCalendar.OfAsync(db, userId, ct);
        var today = calendar.DateAt(clock.GetUtcNow());

        var completions = db.Completions.Where(c => c.Task.Stage.Goal.BoardId == boardId);
        var dates = (await completions.Select(c => new { c.TaskId, c.UserLocalDate }).ToListAsync(ct))
            .ToLookup(c => c.TaskId, c => c.UserLocalDate);
        var due =
            from goal in board.IsActive ? board.Goals.OrderBy(g => g.SortOrder) : Enumerable.Empty<Goal>()
            from stage in goal.Stages.OrderBy(s => s.SortOrder)
            from task in stage.Tasks.OrderBy(t => t.SortOrder)
            let state = Schedule.StateOn(today, task, stage, board.Year, dates[task.Id], calendar.WeekStart)
            where state is { IsDue: true }
            orderby dates[task.Id].Contains(today) // stable: tasks already done once today come last
            select new DueTaskResponse(
                task.Id, task.Title, goal.Id, goal.Title, stage.Title, task.DurationMinutes, task.Frequency,
                task.TimesPerPeriod, task.Amount, goal.Unit, state.Done, state.Quota);

        return new TodayResponse(today, [.. due], await completions.Where(c => c.UserLocalDate == today)
            .OrderByDescending(c => c.CompletedAtUtc).Select(ToResponse).ToListAsync(ct));
    }

    public async Task<List<CompletionResponse>> ListAsync(
        Guid userId, Guid boardId, DateOnly? from, DateOnly? to, CancellationToken ct)
    {
        if (!await db.Boards.AnyAsync(b => b.Id == boardId && b.UserId == userId, ct))
            throw ApiException.NotFound();

        // Includes archived tasks: archiving must not erase history.
        return await db.Completions
            .Where(c => c.Task.Stage.Goal.BoardId == boardId)
            .Where(c => from == null || c.UserLocalDate >= from)
            .Where(c => to == null || c.UserLocalDate <= to)
            .OrderByDescending(c => c.UserLocalDate).ThenByDescending(c => c.CompletedAtUtc)
            .Select(ToResponse)
            .ToListAsync(ct);
    }

    public async Task<CompletionResponse> CreateAsync(
        Guid userId, Guid taskId, CompleteTaskRequest request, CancellationToken ct)
    {
        // The lock makes simultaneous completions of a task take turns, so each sees the one before it.
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var task = await db.Tasks
            .FromSql($"SELECT * FROM Tasks WITH (UPDLOCK, HOLDLOCK) WHERE Id = {taskId}")
            .Include(t => t.Stage.Goal.Board)
            .SingleOrDefaultAsync(t => t.Stage.Goal.Board.UserId == userId, ct)
            ?? throw ApiException.NotFound();

        var goal = task.Stage.Goal;
        var now = clock.GetUtcNow();
        var calendar = await UserCalendar.OfAsync(db, userId, ct);
        var today = calendar.DateAt(now);
        var dates = await db.Completions.Where(c => c.TaskId == taskId).Select(c => c.UserLocalDate).ToListAsync(ct);
        var state = goal.IsArchived || !goal.Board.IsActive
            ? null
            : Schedule.StateOn(today, task, task.Stage, goal.Board.Year, dates, calendar.WeekStart);
        if (state is null)
            throw ApiException.Conflict("task_not_active", "This task cannot be completed today.");
        if (!state.IsDue)
            throw ApiException.Conflict("quota_reached", "This task is already done for now.");
        if (request.DoneBefore is { } seen && seen != state.Done)
            throw ApiException.Conflict("out_of_date", "This task has changed since it was shown.");

        var completion = new Completion
        {
            Task = task,
            TaskTitle = task.Title,
            DurationMinutes = task.DurationMinutes,
            CompletedAtUtc = now,
            UserLocalDate = today,
            Amount = request.Amount ?? task.Amount,
            Note = BoardMapping.Clean(request.Note),
        };
        db.Completions.Add(completion);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return Map(completion);
    }

    public async Task<CompletionResponse> UpdateAsync(
        Guid userId, Guid completionId, SaveCompletionRequest request, CancellationToken ct)
    {
        var completion = await FindAsync(userId, completionId, ct);
        completion.Amount = request.Amount;
        completion.Note = BoardMapping.Clean(request.Note);
        await db.SaveChangesAsync(ct);
        return Map(completion);
    }

    public async Task DeleteAsync(Guid userId, Guid completionId, CancellationToken ct)
    {
        db.Completions.Remove(await FindAsync(userId, completionId, ct));
        await db.SaveChangesAsync(ct);
    }

    private async Task<Completion> FindAsync(Guid userId, Guid completionId, CancellationToken ct) =>
        await db.Completions.Include(c => c.Task.Stage.Goal)
            .SingleOrDefaultAsync(c => c.Id == completionId && c.Task.Stage.Goal.Board.UserId == userId, ct)
        ?? throw ApiException.NotFound();
}
