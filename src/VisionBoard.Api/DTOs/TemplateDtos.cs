using System.ComponentModel.DataAnnotations;
using VisionBoard.Api.Data;
using VisionBoard.Api.Entities;

namespace VisionBoard.Api.DTOs;

public class TemplateQuery
{
    /// <summary>Shows only templates offered in this language, using its text.</summary>
    [Required, RegularExpression("^(ar|en)$")]
    public string Language { get; init; } = "ar";

    [StringLength(100)]
    public string? Search { get; init; }

    /// <summary>Category key.</summary>
    [StringLength(50)]
    public string? Category { get; init; }

    public bool? Featured { get; init; }
}

public class ApplyTemplateRequest
{
    /// <summary>The version the user previewed, so a newer release cannot change what they get.</summary>
    [Required]
    public Guid? VersionId { get; init; }

    [Range(ModelLimits.MinYear, ModelLimits.MaxYear)]
    public int Year { get; init; }

    [Required, RegularExpression("^(ar|en)$")]
    public string Language { get; init; } = "ar";

    /// <summary>The user's customized content. The template's own content is used when omitted.</summary>
    public BoardDraft? Content { get; init; }

    /// <summary>
    /// Must be true when the user already has a board for the year. Its goals are archived, not deleted.
    /// </summary>
    public bool ReplaceExisting { get; init; }
}

public record TemplateCategoryResponse(string Key, string? Name);

public record TemplateSummary(
    Guid Id, string Key, string CategoryKey, string? CategoryName, string ImageKey, bool IsFeatured, string Name,
    string Summary, IReadOnlyList<string> Languages, int GoalCount, int StageCount, int TaskCount);

public record TemplatePreview(
    Guid Id, string Key, string CategoryKey, string ImageKey, bool IsFeatured, Guid VersionId, int VersionNumber, string Language,
    IReadOnlyList<string> Languages, string Name, string Summary, BoardDraft Content);

// Authoring format, also used by the JSON files in Data/Templates.

public class TemplateContent
{
    [Required, MinLength(1)]
    public Dictionary<string, TemplateTranslationContent> Translations { get; init; } = [];

    [Required, NoNullItems, MinLength(1), MaxLength(ModelLimits.GoalsPerBoard)]
    public List<TemplateGoalContent> Goals { get; init; } = [];
}

public record TemplateTranslationContent(
    string Name, string Summary, string BoardTitle, string Subtitle, string Quote, string? QuoteSource = null);

public record TemplateGoalContent(
    LocalizedText Title, LocalizedText Description, int TargetMonth, List<TemplateStageContent> Stages,
    decimal? NumericTarget = null, LocalizedText? Unit = null, string? ImageKey = null);

public record TemplateStageContent(
    LocalizedText Title, int StartMonth, int EndMonth, LocalizedText ExpectedOutcome,
    List<TemplateTaskContent> Tasks, LocalizedText? Description = null, decimal? CumulativeTarget = null);

public record TemplateTaskContent(
    LocalizedText Title, int DurationMinutes, Frequency Frequency, int TimesPerPeriod = 1,
    decimal? Amount = null, LocalizedText? Description = null);
