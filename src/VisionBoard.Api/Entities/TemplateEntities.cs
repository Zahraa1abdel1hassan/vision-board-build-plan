namespace VisionBoard.Api.Entities;

/// <summary>Text in each supported language. A language the template does not offer is null.</summary>
public class LocalizedText
{
    public string? Ar { get; set; }
    public string? En { get; set; }

    public string? In(string language) => language == "ar" ? Ar : En;
}

public class TemplateCategory
{
    public Guid Id { get; set; }
    public required string Key { get; set; }
    public required LocalizedText Name { get; set; }
    public int SortOrder { get; set; }
}

/// <summary>A template's identity and listing state. All of its content belongs to a version.</summary>
public class Template
{
    public Guid Id { get; set; }
    public required string Key { get; set; }
    public Guid CategoryId { get; set; }
    public TemplateCategory Category { get; set; } = null!;

    /// <summary>Gallery picture bundled with the web app.</summary>
    public required string ImageKey { get; set; }

    public bool IsPublished { get; set; }
    public bool IsFeatured { get; set; }
    public int SortOrder { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
    public List<TemplateVersion> Versions { get; set; } = [];
}

/// <summary>Editable while a draft; never changed once <see cref="PublishedAtUtc"/> is set.</summary>
public class TemplateVersion
{
    public Guid Id { get; set; }
    public Guid TemplateId { get; set; }
    public Template Template { get; set; } = null!;
    public int Number { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset? PublishedAtUtc { get; set; }
    public List<TemplateTranslation> Translations { get; set; } = [];
    public List<TemplateGoal> Goals { get; set; } = [];
}

public class TemplateTranslation
{
    public Guid Id { get; set; }
    public Guid VersionId { get; set; }
    public required string Language { get; set; }
    public required string Name { get; set; }
    public required string Summary { get; set; }
    public required string BoardTitle { get; set; }
    public required string Subtitle { get; set; }
    public required string Quote { get; set; }
    public string? QuoteSource { get; set; }
}

public class TemplateGoal
{
    public Guid Id { get; set; }
    public Guid VersionId { get; set; }
    public int SortOrder { get; set; }
    public required LocalizedText Title { get; set; }
    public required LocalizedText Description { get; set; }
    public int TargetMonth { get; set; }
    public decimal? NumericTarget { get; set; }
    public LocalizedText Unit { get; set; } = new();
    public string? ImageKey { get; set; }
    public List<TemplateStage> Stages { get; set; } = [];
}

public class TemplateStage
{
    public Guid Id { get; set; }
    public Guid GoalId { get; set; }
    public int SortOrder { get; set; }
    public required LocalizedText Title { get; set; }
    public LocalizedText Description { get; set; } = new();
    public int StartMonth { get; set; }
    public int EndMonth { get; set; }
    public required LocalizedText ExpectedOutcome { get; set; }
    public decimal? CumulativeTarget { get; set; }
    public List<TemplateTask> Tasks { get; set; } = [];
}

public class TemplateTask
{
    public Guid Id { get; set; }
    public Guid StageId { get; set; }
    public int SortOrder { get; set; }
    public required LocalizedText Title { get; set; }
    public LocalizedText Description { get; set; } = new();
    public int DurationMinutes { get; set; }
    public Frequency Frequency { get; set; }
    public int TimesPerPeriod { get; set; } = 1;
    public decimal? Amount { get; set; }
}
