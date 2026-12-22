using VisionBoard.Api.DTOs;
using VisionBoard.Api.Entities;

namespace VisionBoard.Api.Services;

/// <summary>Copies validated request data onto entities. Empty optional text is stored as null.</summary>
public static class BoardMapping
{
    public static void Apply(this Board board, SaveBoardRequest r)
    {
        board.Year = r.Year;
        board.Title = r.Title.Trim();
        board.Subtitle = Clean(r.Subtitle);
        board.Quote = Clean(r.Quote);
        board.QuoteSource = Clean(r.QuoteSource);
        board.IsActive = r.IsActive;
    }

    public static void Apply(this Board board, BoardDraft draft)
    {
        board.Title = draft.Title.Trim();
        board.Subtitle = Clean(draft.Subtitle);
        board.Quote = Clean(draft.Quote);
        board.QuoteSource = Clean(draft.QuoteSource);
    }

    public static void Apply(this Goal goal, SaveGoalRequest r)
    {
        goal.Title = r.Title.Trim();
        goal.Description = Clean(r.Description);
        goal.TargetMonth = r.TargetMonth;
        goal.NumericTarget = r.NumericTarget;
        goal.Unit = Clean(r.Unit);
        goal.PhotoId = r.PhotoId;
        goal.ImageKey = r.ImageKey;
    }

    public static void Apply(this Stage stage, SaveStageRequest r)
    {
        stage.Title = r.Title.Trim();
        stage.Description = Clean(r.Description);
        stage.StartMonth = r.StartMonth;
        stage.EndMonth = r.EndMonth;
        stage.ExpectedOutcome = Clean(r.ExpectedOutcome);
        stage.CumulativeTarget = r.CumulativeTarget;
        stage.IsCompleted = r.IsCompleted;
    }

    public static void Apply(this TaskItem task, SaveTaskRequest r)
    {
        task.Title = r.Title.Trim();
        task.Description = Clean(r.Description);
        task.DurationMinutes = r.DurationMinutes;
        task.Frequency = r.Frequency;
        task.TimesPerPeriod = r.TimesPerPeriod;
        task.Amount = r.Amount;
        task.IsActive = r.IsActive;
    }

    public static Goal ToGoal(this GoalDraft draft, int sortOrder)
    {
        var goal = new Goal { Title = "", SortOrder = sortOrder };
        goal.Apply(draft);
        goal.Stages = [.. draft.Stages.Select((stageDraft, stageIndex) =>
        {
            var stage = new Stage { Title = "", SortOrder = stageIndex };
            stage.Apply(stageDraft);
            stage.Tasks = [.. stageDraft.Tasks.Select((taskDraft, taskIndex) =>
            {
                var task = new TaskItem { Title = "", SortOrder = taskIndex };
                task.Apply(taskDraft);
                return task;
            })];
            return stage;
        })];
        return goal;
    }

    public static string? Clean(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();
}
