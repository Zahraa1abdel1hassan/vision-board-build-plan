using VisionBoard.Api.Entities;

namespace VisionBoard.Api.Services;

/// <summary>What progress needs to know about one completion.</summary>
public record CompletionFact(Guid GoalId, Guid TaskId, DateOnly Date, decimal? Amount);

/// <summary>
/// Done and Total are amounts for numeric goals and numbers of completions for the others.
/// Ratio is between 0 and 1.
/// </summary>
public record GoalProgress(decimal Done, decimal Total, decimal Ratio);

public static class ProgressCalculator
{
    /// <summary>
    /// <paramref name="completions"/> are all completions of the goal, also those of archived tasks. They
    /// always count, so archiving a task drops only what was left of it.
    /// </summary>
    public static GoalProgress Of(
        Goal goal, int year, IReadOnlyCollection<CompletionFact> completions, DayOfWeek weekStart)
    {
        decimal done, total;
        if (goal.NumericTarget is { } target)
        {
            done = completions.Sum(c => c.Amount ?? 0);
            total = target;
        }
        else
        {
            var dates = completions.ToLookup(c => c.TaskId, c => c.Date);
            done = completions.Count;
            total = done + goal.Stages.Sum(stage =>
                stage.Tasks.Sum(task => Schedule.MissingFrom(task, stage, year, dates[task.Id], weekStart)));
        }
        return new GoalProgress(done, total, total == 0 ? 0 : Math.Min(1, done / total));
    }
}
