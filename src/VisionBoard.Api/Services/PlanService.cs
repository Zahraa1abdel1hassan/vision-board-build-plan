using Microsoft.EntityFrameworkCore;
using VisionBoard.Api.Data;
using VisionBoard.Api.DTOs;
using VisionBoard.Api.Entities;
using VisionBoard.Api.Middleware;

namespace VisionBoard.Api.Services;

/// <summary>
/// Goals, stages and tasks. Every lookup goes through the owning board, so another user's id is
/// indistinguishable from a missing one.
/// </summary>
public interface IPlanService
{
    Task<GoalResponse> CreateGoalAsync(Guid userId, Guid boardId, SaveGoalRequest request, CancellationToken ct);
    Task<GoalResponse> UpdateGoalAsync(Guid userId, Guid goalId, SaveGoalRequest request, CancellationToken ct);
    Task SetGoalArchivedAsync(Guid userId, Guid goalId, bool archived, CancellationToken ct);
    Task ReorderGoalsAsync(Guid userId, Guid boardId, List<Guid> ids, CancellationToken ct);

    Task<StageResponse> CreateStageAsync(Guid userId, Guid goalId, SaveStageRequest request, CancellationToken ct);
    Task<StageResponse> UpdateStageAsync(Guid userId, Guid stageId, SaveStageRequest request, CancellationToken ct);
    Task SetStageArchivedAsync(Guid userId, Guid stageId, bool archived, CancellationToken ct);
    Task ReorderStagesAsync(Guid userId, Guid goalId, List<Guid> ids, CancellationToken ct);

    Task<TaskResponse> CreateTaskAsync(Guid userId, Guid stageId, SaveTaskRequest request, CancellationToken ct);
    Task<TaskResponse> UpdateTaskAsync(Guid userId, Guid taskId, SaveTaskRequest request, CancellationToken ct);
    Task SetTaskArchivedAsync(Guid userId, Guid taskId, bool archived, CancellationToken ct);
    Task ReorderTasksAsync(Guid userId, Guid stageId, List<Guid> ids, CancellationToken ct);
}

public class PlanService(AppDbContext db, IPhotoService photos, TimeProvider clock) : IPlanService
{
    public async Task<GoalResponse> CreateGoalAsync(
        Guid userId, Guid boardId, SaveGoalRequest request, CancellationToken ct)
    {
        var board = await db.Boards.Include(b => b.Goals)
            .SingleOrDefaultAsync(b => b.Id == boardId && b.UserId == userId, ct) ?? throw ApiException.NotFound();
        EnsureRoom(board.Goals, ModelLimits.GoalsPerBoard);
        await photos.EnsureOwnedAsync(userId, [request.PhotoId], ct);

        var goal = new Goal { Title = "", SortOrder = NextOrder(board.Goals) };
        goal.Apply(request);
        board.Goals.Add(goal);
        await SaveAsync(board, ct);
        return GoalResponse.From(goal);
    }

    public async Task<GoalResponse> UpdateGoalAsync(
        Guid userId, Guid goalId, SaveGoalRequest request, CancellationToken ct)
    {
        var goal = await db.Goals.Include(g => g.Board).AsSplitQuery()
            .Include(g => g.Stages.Where(s => !s.IsArchived)).ThenInclude(s => s.Tasks.Where(t => !t.IsArchived))
            .SingleOrDefaultAsync(g => g.Id == goalId && g.Board.UserId == userId, ct) ?? throw ApiException.NotFound();
        await photos.EnsureOwnedAsync(userId, [request.PhotoId], ct);
        goal.Apply(request);
        await SaveAsync(goal.Board, ct);
        return GoalResponse.From(goal);
    }

    public async Task SetGoalArchivedAsync(Guid userId, Guid goalId, bool archived, CancellationToken ct)
    {
        var goal = await db.Goals.Include(g => g.Board).ThenInclude(b => b.Goals)
            .SingleOrDefaultAsync(g => g.Id == goalId && g.Board.UserId == userId, ct) ?? throw ApiException.NotFound();
        SetArchived(goal, goal.Board.Goals, archived, ModelLimits.GoalsPerBoard);
        await SaveAsync(goal.Board, ct);
    }

    public async Task ReorderGoalsAsync(Guid userId, Guid boardId, List<Guid> ids, CancellationToken ct)
    {
        var board = await db.Boards.Include(b => b.Goals)
            .SingleOrDefaultAsync(b => b.Id == boardId && b.UserId == userId, ct) ?? throw ApiException.NotFound();
        Reorder(board.Goals, ids);
        await SaveAsync(board, ct);
    }

    public async Task<StageResponse> CreateStageAsync(
        Guid userId, Guid goalId, SaveStageRequest request, CancellationToken ct)
    {
        var goal = await GoalWithStagesAsync(userId, goalId, ct);
        EnsureRoom(goal.Stages, ModelLimits.StagesPerGoal);
        var stage = new Stage { Title = "", SortOrder = NextOrder(goal.Stages) };
        stage.Apply(request);
        goal.Stages.Add(stage);
        await SaveAsync(goal.Board, ct);
        return StageResponse.From(stage);
    }

    public async Task<StageResponse> UpdateStageAsync(
        Guid userId, Guid stageId, SaveStageRequest request, CancellationToken ct)
    {
        var stage = await db.Stages.Include(s => s.Goal.Board).Include(s => s.Tasks.Where(t => !t.IsArchived))
            .SingleOrDefaultAsync(s => s.Id == stageId && s.Goal.Board.UserId == userId, ct)
            ?? throw ApiException.NotFound();
        stage.Apply(request);
        await SaveAsync(stage.Goal.Board, ct);
        return StageResponse.From(stage);
    }

    public async Task SetStageArchivedAsync(Guid userId, Guid stageId, bool archived, CancellationToken ct)
    {
        var goalId = await db.Stages.Where(s => s.Id == stageId).Select(s => s.GoalId).SingleOrDefaultAsync(ct);
        var goal = await GoalWithStagesAsync(userId, goalId, ct);
        SetArchived(goal.Stages.Single(s => s.Id == stageId), goal.Stages, archived, ModelLimits.StagesPerGoal);
        await SaveAsync(goal.Board, ct);
    }

    public async Task ReorderStagesAsync(Guid userId, Guid goalId, List<Guid> ids, CancellationToken ct)
    {
        var goal = await GoalWithStagesAsync(userId, goalId, ct);
        Reorder(goal.Stages, ids);
        await SaveAsync(goal.Board, ct);
    }

    public async Task<TaskResponse> CreateTaskAsync(
        Guid userId, Guid stageId, SaveTaskRequest request, CancellationToken ct)
    {
        var stage = await StageWithTasksAsync(userId, stageId, ct);
        EnsureRoom(stage.Tasks, ModelLimits.TasksPerStage);
        var task = new TaskItem { Title = "", SortOrder = NextOrder(stage.Tasks) };
        task.Apply(request);
        stage.Tasks.Add(task);
        await SaveAsync(stage.Goal.Board, ct);
        return TaskResponse.From(task);
    }

    public async Task<TaskResponse> UpdateTaskAsync(
        Guid userId, Guid taskId, SaveTaskRequest request, CancellationToken ct)
    {
        var task = await db.Tasks.Include(t => t.Stage.Goal.Board)
            .SingleOrDefaultAsync(t => t.Id == taskId && t.Stage.Goal.Board.UserId == userId, ct)
            ?? throw ApiException.NotFound();
        task.Apply(request);
        await SaveAsync(task.Stage.Goal.Board, ct);
        return TaskResponse.From(task);
    }

    public async Task SetTaskArchivedAsync(Guid userId, Guid taskId, bool archived, CancellationToken ct)
    {
        var stageId = await db.Tasks.Where(t => t.Id == taskId).Select(t => t.StageId).SingleOrDefaultAsync(ct);
        var stage = await StageWithTasksAsync(userId, stageId, ct);
        SetArchived(stage.Tasks.Single(t => t.Id == taskId), stage.Tasks, archived, ModelLimits.TasksPerStage);
        await SaveAsync(stage.Goal.Board, ct);
    }

    public async Task ReorderTasksAsync(Guid userId, Guid stageId, List<Guid> ids, CancellationToken ct)
    {
        var stage = await StageWithTasksAsync(userId, stageId, ct);
        Reorder(stage.Tasks, ids);
        await SaveAsync(stage.Goal.Board, ct);
    }

    private async Task<Goal> GoalWithStagesAsync(Guid userId, Guid goalId, CancellationToken ct) =>
        await db.Goals.Include(g => g.Board).Include(g => g.Stages)
            .SingleOrDefaultAsync(g => g.Id == goalId && g.Board.UserId == userId, ct)
        ?? throw ApiException.NotFound();

    private async Task<Stage> StageWithTasksAsync(Guid userId, Guid stageId, CancellationToken ct) =>
        await db.Stages.Include(s => s.Goal.Board).Include(s => s.Tasks)
            .SingleOrDefaultAsync(s => s.Id == stageId && s.Goal.Board.UserId == userId, ct)
        ?? throw ApiException.NotFound();

    private async Task SaveAsync(Board board, CancellationToken ct)
    {
        board.UpdatedAtUtc = clock.GetUtcNow();
        await db.SaveChangesAsync(ct);
    }

    private static int NextOrder(IEnumerable<IPlanItem> siblings) =>
        siblings.Select(s => s.SortOrder).DefaultIfEmpty(-1).Max() + 1;

    private static void EnsureRoom(IEnumerable<IPlanItem> siblings, int limit)
    {
        if (siblings.Count(s => !s.IsArchived) >= limit)
            throw ApiException.Conflict("limit_reached", $"No more than {limit} items are allowed here.");
    }

    private static void SetArchived(IPlanItem item, IReadOnlyList<IPlanItem> siblings, bool archived, int limit)
    {
        if (item.IsArchived == archived) return;
        if (!archived)
        {
            EnsureRoom(siblings, limit);
            item.SortOrder = NextOrder(siblings);
        }
        item.IsArchived = archived;
    }

    private static void Reorder(IEnumerable<IPlanItem> siblings, List<Guid> ids)
    {
        var active = siblings.Where(s => !s.IsArchived).ToDictionary(s => s.Id);
        if (ids.Count != active.Count || !active.Keys.ToHashSet().SetEquals(ids))
            throw ApiException.Invalid("order_mismatch", "The list must contain every current item exactly once.");
        for (var i = 0; i < ids.Count; i++) active[ids[i]].SortOrder = i;
    }
}
