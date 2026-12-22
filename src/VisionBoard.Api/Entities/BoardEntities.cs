using System.Text.Json.Serialization;

namespace VisionBoard.Api.Entities;

[JsonConverter(typeof(JsonStringEnumConverter<Frequency>))]
public enum Frequency { Once, Weekly, Monthly }

/// <summary>Content the user arranges by hand and that is archived rather than deleted.</summary>
public interface IPlanItem
{
    Guid Id { get; }
    int SortOrder { get; set; }
    bool IsArchived { get; set; }
}

public class Board
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public int Year { get; set; }
    public required string Title { get; set; }
    public string? Subtitle { get; set; }
    public string? Quote { get; set; }
    public string? QuoteSource { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset UpdatedAtUtc { get; set; }
    public List<Goal> Goals { get; set; } = [];
}

public class Goal : IPlanItem
{
    public Guid Id { get; set; }
    public Guid BoardId { get; set; }
    public Board Board { get; set; } = null!;
    public required string Title { get; set; }
    public string? Description { get; set; }
    public int SortOrder { get; set; }
    public int TargetMonth { get; set; }
    public decimal? NumericTarget { get; set; }
    public string? Unit { get; set; }
    public Guid? PhotoId { get; set; }

    /// <summary>Picture bundled with the web app, shown until the user adds a photo.</summary>
    public string? ImageKey { get; set; }

    public bool IsArchived { get; set; }
    public List<Stage> Stages { get; set; } = [];
}

public class Stage : IPlanItem
{
    public Guid Id { get; set; }
    public Guid GoalId { get; set; }
    public Goal Goal { get; set; } = null!;
    public required string Title { get; set; }
    public string? Description { get; set; }
    public int SortOrder { get; set; }
    public int StartMonth { get; set; }
    public int EndMonth { get; set; }
    public string? ExpectedOutcome { get; set; }

    /// <summary>Total the goal should have reached by the end of this stage.</summary>
    public decimal? CumulativeTarget { get; set; }

    public bool IsCompleted { get; set; }
    public bool IsArchived { get; set; }
    public List<TaskItem> Tasks { get; set; } = [];
}

/// <summary>The specification's "Task", renamed to avoid System.Threading.Tasks.Task.</summary>
public class TaskItem : IPlanItem
{
    public Guid Id { get; set; }
    public Guid StageId { get; set; }
    public Stage Stage { get; set; } = null!;
    public required string Title { get; set; }
    public string? Description { get; set; }
    public int DurationMinutes { get; set; }
    public Frequency Frequency { get; set; }
    public int TimesPerPeriod { get; set; } = 1;

    /// <summary>Default amount one completion adds to the goal's numeric progress.</summary>
    public decimal? Amount { get; set; }

    public bool IsActive { get; set; } = true;
    public bool IsArchived { get; set; }
    public int SortOrder { get; set; }
    public List<Completion> Completions { get; set; } = [];
}

public class Completion
{
    public Guid Id { get; set; }
    public Guid TaskId { get; set; }
    public TaskItem Task { get; set; } = null!;

    /// <summary>Title and duration as they were, so that editing the task later does not rewrite history.</summary>
    public required string TaskTitle { get; set; }

    public int DurationMinutes { get; set; }
    public DateTimeOffset CompletedAtUtc { get; set; }

    /// <summary>Calendar date in the user's time zone when the task was completed.</summary>
    public DateOnly UserLocalDate { get; set; }

    public decimal? Amount { get; set; }
    public string? Note { get; set; }
}

/// <summary>The user's reflection on one day.</summary>
public class DailyNote
{
    public Guid Id { get; set; }
    public Guid BoardId { get; set; }
    public DateOnly UserLocalDate { get; set; }
    public required string Text { get; set; }
}

public class Photo
{
    public Guid Id { get; set; }
    public Guid OwnerId { get; set; }

    /// <summary>Random name on disk. Never sent to clients.</summary>
    public required string StorageName { get; set; }

    public required string MimeType { get; set; }
    public long SizeBytes { get; set; }
    public int Width { get; set; }
    public int Height { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
}
