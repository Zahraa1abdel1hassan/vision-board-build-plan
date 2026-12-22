using System.ComponentModel.DataAnnotations;
using VisionBoard.Api.Data;
using VisionBoard.Api.Entities;
using VisionBoard.Api.Services;

namespace VisionBoard.Api.DTOs;

// Requests. "Save" requests serve both create and full update.

public class SaveBoardRequest
{
    [Range(ModelLimits.MinYear, ModelLimits.MaxYear)]
    public int Year { get; init; }

    [Required, StringLength(ModelLimits.Title)]
    public string Title { get; init; } = "";

    [StringLength(ModelLimits.Title)]
    public string? Subtitle { get; init; }

    [StringLength(ModelLimits.Quote)]
    public string? Quote { get; init; }

    [StringLength(ModelLimits.QuoteSource)]
    public string? QuoteSource { get; init; }

    public bool IsActive { get; init; } = true;
}

public class SaveGoalRequest : IValidatableObject
{
    [Required, StringLength(ModelLimits.Title)]
    public string Title { get; init; } = "";

    [StringLength(ModelLimits.Description)]
    public string? Description { get; init; }

    [Range(1, 12)]
    public int TargetMonth { get; init; }

    [Amount]
    public decimal? NumericTarget { get; init; }

    [StringLength(ModelLimits.Unit)]
    public string? Unit { get; init; }

    public Guid? PhotoId { get; init; }

    /// <summary>Bundled picture, shown when there is no photo.</summary>
    [RegularExpression(ModelLimits.ImageKeyPattern)]
    public string? ImageKey { get; init; }

    public virtual IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (NumericTarget is not null && string.IsNullOrWhiteSpace(Unit))
            yield return new ValidationResult("A numeric target needs a unit.", [nameof(Unit)]);
    }
}

public class SaveStageRequest : IValidatableObject
{
    [Required, StringLength(ModelLimits.Title)]
    public string Title { get; init; } = "";

    [StringLength(ModelLimits.Description)]
    public string? Description { get; init; }

    [Range(1, 12)]
    public int StartMonth { get; init; }

    [Range(1, 12)]
    public int EndMonth { get; init; }

    [StringLength(ModelLimits.Description)]
    public string? ExpectedOutcome { get; init; }

    [Amount]
    public decimal? CumulativeTarget { get; init; }

    public bool IsCompleted { get; init; }

    public virtual IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (StartMonth > EndMonth)
            yield return new ValidationResult("The stage must not end before it starts.", [nameof(EndMonth)]);
    }
}

public class SaveTaskRequest : IValidatableObject
{
    [Required, StringLength(ModelLimits.Title)]
    public string Title { get; init; } = "";

    [StringLength(ModelLimits.Description)]
    public string? Description { get; init; }

    [Range(1, ModelLimits.MaxDurationMinutes)]
    public int DurationMinutes { get; init; }

    [EnumDataType(typeof(Frequency))]
    public Frequency Frequency { get; init; }

    [Range(1, ModelLimits.MaxTimesPerPeriod)]
    public int TimesPerPeriod { get; init; } = 1;

    [Amount]
    public decimal? Amount { get; init; }

    public bool IsActive { get; init; } = true;

    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (Frequency == Frequency.Once && TimesPerPeriod != 1)
            yield return new ValidationResult("A one-time task happens once.", [nameof(TimesPerPeriod)]);
    }
}

public class ReorderRequest
{
    /// <summary>Every unarchived sibling, in the wanted order.</summary>
    [Required, MaxLength(500)]
    public List<Guid> Ids { get; init; } = [];
}

public class SaveCompletionRequest
{
    /// <summary>Defaults to the task's amount when creating.</summary>
    [Amount]
    public decimal? Amount { get; init; }

    [StringLength(ModelLimits.Note)]
    public string? Note { get; init; }
}

public class CompleteTaskRequest : SaveCompletionRequest
{
    /// <summary>
    /// Completions the user saw for the current period. When it no longer matches, the request is a repeat
    /// or comes from an outdated page, and nothing is recorded.
    /// </summary>
    [Range(0, int.MaxValue)]
    public int? DoneBefore { get; init; }
}

public class SaveDailyNoteRequest
{
    /// <summary>Empty removes the note.</summary>
    [StringLength(ModelLimits.Note)]
    public string? Text { get; init; }
}

// A whole board's content, used to preview, customize and apply templates.

public class BoardDraft
{
    [Required, StringLength(ModelLimits.Title)]
    public string Title { get; init; } = "";

    [StringLength(ModelLimits.Title)]
    public string? Subtitle { get; init; }

    [StringLength(ModelLimits.Quote)]
    public string? Quote { get; init; }

    [StringLength(ModelLimits.QuoteSource)]
    public string? QuoteSource { get; init; }

    [Required, NoNullItems, MaxLength(ModelLimits.GoalsPerBoard)]
    public List<GoalDraft> Goals { get; init; } = [];
}

public class GoalDraft : SaveGoalRequest
{
    [Required, NoNullItems, MaxLength(ModelLimits.StagesPerGoal)]
    public List<StageDraft> Stages { get; init; } = [];
}

public class StageDraft : SaveStageRequest
{
    [Required, NoNullItems, MaxLength(ModelLimits.TasksPerStage)]
    public List<SaveTaskRequest> Tasks { get; init; } = [];
}

// Responses.

public record BoardSummary(
    Guid Id, int Year, string Title, string? Subtitle, bool IsActive, DateTimeOffset UpdatedAtUtc);

/// <param name="ServerTimeUtc">Lets clients work with the server's date when the device clock is wrong.</param>
public record BoardResponse(
    Guid Id, int Year, string Title, string? Subtitle, string? Quote, string? QuoteSource, bool IsActive,
    DateTimeOffset CreatedAtUtc, DateTimeOffset UpdatedAtUtc, DateTimeOffset ServerTimeUtc,
    IReadOnlyList<GoalResponse> Goals)
{
    public static BoardResponse From(Board b, DateTimeOffset now, Func<Goal, GoalProgress> progressOf) => new(
        b.Id, b.Year, b.Title, b.Subtitle, b.Quote, b.QuoteSource, b.IsActive, b.CreatedAtUtc, b.UpdatedAtUtc, now,
        [.. b.Goals.OrderBy(g => g.SortOrder).Select(g => GoalResponse.From(g) with { Progress = progressOf(g) })]);
}

public record GoalResponse(
    Guid Id, string Title, string? Description, int SortOrder, int TargetMonth, decimal? NumericTarget,
    string? Unit, Guid? PhotoId, string? ImageKey, bool IsArchived, IReadOnlyList<StageResponse> Stages)
{
    /// <summary>Only filled when the goal is part of a board response.</summary>
    public GoalProgress? Progress { get; init; }

    public static GoalResponse From(Goal g) => new(
        g.Id, g.Title, g.Description, g.SortOrder, g.TargetMonth, g.NumericTarget, g.Unit, g.PhotoId,
        g.ImageKey, g.IsArchived, [.. g.Stages.OrderBy(s => s.SortOrder).Select(StageResponse.From)]);
}

public record StageResponse(
    Guid Id, string Title, string? Description, int SortOrder, int StartMonth, int EndMonth,
    string? ExpectedOutcome, decimal? CumulativeTarget, bool IsCompleted, bool IsArchived,
    IReadOnlyList<TaskResponse> Tasks)
{
    public static StageResponse From(Stage s) => new(
        s.Id, s.Title, s.Description, s.SortOrder, s.StartMonth, s.EndMonth, s.ExpectedOutcome,
        s.CumulativeTarget, s.IsCompleted, s.IsArchived,
        [.. s.Tasks.OrderBy(t => t.SortOrder).Select(TaskResponse.From)]);
}

public record TaskResponse(
    Guid Id, string Title, string? Description, int DurationMinutes, Frequency Frequency, int TimesPerPeriod,
    decimal? Amount, bool IsActive, bool IsArchived, int SortOrder)
{
    public static TaskResponse From(TaskItem t) => new(
        t.Id, t.Title, t.Description, t.DurationMinutes, t.Frequency, t.TimesPerPeriod, t.Amount,
        t.IsActive, t.IsArchived, t.SortOrder);
}

public record CompletionResponse(
    Guid Id, Guid TaskId, string TaskTitle, Guid GoalId, string GoalTitle, string? Unit, int DurationMinutes,
    DateTimeOffset CompletedAtUtc, DateOnly UserLocalDate, decimal? Amount, string? Note);

/// <summary>Date is the user's local date. Completed holds what was done on it, newest first.</summary>
public record TodayResponse(
    DateOnly Date, IReadOnlyList<DueTaskResponse> Due, IReadOnlyList<CompletionResponse> Completed);

/// <summary>Done and Quota are for the current week or month.</summary>
public record DueTaskResponse(
    Guid TaskId, string Title, Guid GoalId, string GoalTitle, string StageTitle, int DurationMinutes,
    Frequency Frequency, int TimesPerPeriod, decimal? Amount, string? Unit, int Done, int Quota);

public record DailyNoteResponse(DateOnly Date, string Text);

public record PhotoResponse(
    Guid Id, string MimeType, long SizeBytes, int Width, int Height, DateTimeOffset CreatedAtUtc);
