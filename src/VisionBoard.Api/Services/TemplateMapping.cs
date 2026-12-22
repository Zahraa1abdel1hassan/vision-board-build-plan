using System.ComponentModel.DataAnnotations;
using VisionBoard.Api.DTOs;
using VisionBoard.Api.Entities;

namespace VisionBoard.Api.Services;

public static class TemplateMapping
{
    public static readonly string[] Languages = ["ar", "en"];

    /// <summary>Fills an empty version. Text objects are copied so that no two entities share one.</summary>
    public static TemplateVersion ToVersion(this TemplateContent content, int number, DateTimeOffset now) => new()
    {
        Number = number,
        CreatedAtUtc = now,
        Translations = [.. content.Translations.Select(t => new TemplateTranslation
        {
            Language = t.Key,
            Name = t.Value.Name,
            Summary = t.Value.Summary,
            BoardTitle = t.Value.BoardTitle,
            Subtitle = t.Value.Subtitle,
            Quote = t.Value.Quote,
            QuoteSource = t.Value.QuoteSource,
        })],
        Goals = [.. content.Goals.Select((g, goalIndex) => new TemplateGoal
        {
            SortOrder = goalIndex,
            Title = Copy(g.Title),
            Description = Copy(g.Description),
            TargetMonth = g.TargetMonth,
            NumericTarget = g.NumericTarget,
            Unit = Copy(g.Unit),
            ImageKey = g.ImageKey,
            Stages = [.. g.Stages.Select((s, stageIndex) => new TemplateStage
            {
                SortOrder = stageIndex,
                Title = Copy(s.Title),
                Description = Copy(s.Description),
                StartMonth = s.StartMonth,
                EndMonth = s.EndMonth,
                ExpectedOutcome = Copy(s.ExpectedOutcome),
                CumulativeTarget = s.CumulativeTarget,
                Tasks = [.. s.Tasks.Select((t, taskIndex) => new TemplateTask
                {
                    SortOrder = taskIndex,
                    Title = Copy(t.Title),
                    Description = Copy(t.Description),
                    DurationMinutes = t.DurationMinutes,
                    Frequency = t.Frequency,
                    TimesPerPeriod = t.TimesPerPeriod,
                    Amount = t.Amount,
                })],
            })],
        })],
    };

    /// <summary>The version's content in one language, in the form users customize and apply.</summary>
    public static BoardDraft ToDraft(this TemplateVersion version, string language)
    {
        var text = version.Translations.Single(t => t.Language == language);
        return new BoardDraft
        {
            Title = text.BoardTitle,
            Subtitle = text.Subtitle,
            Quote = text.Quote,
            QuoteSource = text.QuoteSource,
            Goals = [.. version.Goals.OrderBy(g => g.SortOrder).Select(g => new GoalDraft
            {
                Title = g.Title.In(language) ?? "",
                Description = g.Description.In(language),
                TargetMonth = g.TargetMonth,
                NumericTarget = g.NumericTarget,
                Unit = g.Unit.In(language),
                ImageKey = g.ImageKey,
                Stages = [.. g.Stages.OrderBy(s => s.SortOrder).Select(s => new StageDraft
                {
                    Title = s.Title.In(language) ?? "",
                    Description = s.Description.In(language),
                    StartMonth = s.StartMonth,
                    EndMonth = s.EndMonth,
                    ExpectedOutcome = s.ExpectedOutcome.In(language),
                    CumulativeTarget = s.CumulativeTarget,
                    Tasks = [.. s.Tasks.OrderBy(t => t.SortOrder).Select(t => new SaveTaskRequest
                    {
                        Title = t.Title.In(language) ?? "",
                        Description = t.Description.In(language),
                        DurationMinutes = t.DurationMinutes,
                        Frequency = t.Frequency,
                        TimesPerPeriod = t.TimesPerPeriod,
                        Amount = t.Amount,
                    })],
                })],
            })],
        };
    }

    /// <summary>
    /// Problems that would make the content incomplete or impossible to apply, in any offered language.
    /// Uses the same rules as user requests.
    /// </summary>
    public static List<string> FindProblems(this TemplateContent content)
    {
        var problems = new List<string>();
        Check(content, "template");
        if (problems.Count > 0) return problems;

        var version = content.ToVersion(1, default);
        foreach (var translation in version.Translations)
        {
            var language = translation.Language;
            if (!Languages.Contains(language))
            {
                problems.Add($"Unsupported language '{language}'.");
                continue;
            }
            Text(translation.Name, $"{language}: name");
            Text(translation.Summary, $"{language}: summary");
            Text(translation.Subtitle, $"{language}: subtitle");
            Text(translation.Quote, $"{language}: quote");

            var draft = version.ToDraft(language);
            Check(draft, $"{language}: board");
            foreach (var (goal, g) in draft.Goals.Select((x, i) => (x, i + 1)))
            {
                var goalPath = $"{language}: goal {g}";
                Check(goal, goalPath);
                Text(goal.Description, $"{goalPath} description");
                if (goal.Stages.Count == 0) problems.Add($"{goalPath} has no stages.");
                foreach (var (stage, s) in goal.Stages.Select((x, i) => (x, i + 1)))
                {
                    var stagePath = $"{goalPath} stage {s}";
                    Check(stage, stagePath);
                    Text(stage.ExpectedOutcome, $"{stagePath} expected outcome");
                    if (stage.Tasks.Count == 0) problems.Add($"{stagePath} has no tasks.");
                    foreach (var (task, t) in stage.Tasks.Select((x, i) => (x, i + 1)))
                        Check(task, $"{stagePath} task {t}");
                }
            }
        }
        return problems;

        void Text(string? value, string path)
        {
            if (string.IsNullOrWhiteSpace(value)) problems.Add($"{path} is empty.");
        }

        void Check(object value, string path)
        {
            var results = new List<ValidationResult>();
            Validator.TryValidateObject(value, new ValidationContext(value), results, validateAllProperties: true);
            problems.AddRange(results.Select(r => $"{path}: {r.ErrorMessage}"));
        }
    }

    private static LocalizedText Copy(LocalizedText? text) => new() { Ar = text?.Ar, En = text?.En };
}
