using VisionBoard.Api.Data;
using VisionBoard.Api.DTOs;
using VisionBoard.Api.Entities;
using VisionBoard.Api.Services;

namespace VisionBoard.Tests;

public class BuiltInTemplateTests
{
    public static TheoryData<string> Keys => new(TemplateSeeder.ReadTemplates().Select(t => t.Key));

    private static BuiltInTemplate Find(string key) => TemplateSeeder.ReadTemplates().Single(t => t.Key == key);

    [Fact]
    public void There_are_ten_templates_covering_every_category()
    {
        var templates = TemplateSeeder.ReadTemplates();
        Assert.Equal(10, templates.Select(t => t.Key).Distinct().Count());
        Assert.Equal(
            TemplateSeeder.ReadCategories().Select(c => c.Key).Order(),
            templates.Select(t => t.Category).Distinct().Order());
    }

    [Theory, MemberData(nameof(Keys))]
    public void Content_is_complete_in_both_languages(string key)
    {
        var content = Find(key).Content;
        Assert.Equal(["ar", "en"], content.Translations.Keys.Order());
        Assert.Empty(content.FindProblems());
    }

    [Theory, MemberData(nameof(Keys))]
    public void Content_is_substantial(string key)
    {
        var goals = Find(key).Content.Goals;
        Assert.InRange(goals.Count, 3, 5);
        Assert.All(goals, g => Assert.True(g.Stages.Count >= 2));
        Assert.All(goals.SelectMany(g => g.Stages), s => Assert.True(s.Tasks.Count >= 2));
        Assert.Equal(goals.Count, goals.Select(g => g.Title.En).Distinct().Count());
    }

    [Theory, MemberData(nameof(Keys))]
    public void Stages_run_in_order_and_end_at_the_target_month(string key) =>
        Assert.All(Find(key).Content.Goals, goal =>
        {
            Assert.All(goal.Stages.Zip(goal.Stages.Skip(1)), p => Assert.True(p.First.EndMonth < p.Second.StartMonth));
            Assert.Equal(goal.TargetMonth, goal.Stages[^1].EndMonth);
        });

    /// <summary>Doing every planned task must reach exactly the numbers the template promises.</summary>
    [Theory, MemberData(nameof(Keys))]
    public void Numeric_targets_match_the_planned_amounts(string key) =>
        Assert.All(Find(key).Content.Goals.Where(g => g.NumericTarget is not null), goal =>
        {
            decimal total = 0;
            foreach (var stage in goal.Stages)
            {
                foreach (var task in stage.Tasks.Where(t => t.Amount is not null))
                {
                    Assert.NotEqual(Frequency.Weekly, task.Frequency);
                    var periods = task.Frequency == Frequency.Once ? 1 : stage.EndMonth - stage.StartMonth + 1;
                    total += task.Amount!.Value * task.TimesPerPeriod * periods;
                }
                Assert.Equal(stage.CumulativeTarget, total);
            }
            Assert.Equal(goal.NumericTarget, total);
        });

    [Fact]
    public void Problems_are_reported_for_text_missing_in_one_language()
    {
        var content = Find("my-2027-vision").Content;
        content.Goals[0].Title.En = null;
        Assert.Contains(content.FindProblems(), p => p.StartsWith("en: goal 1"));
    }
}
