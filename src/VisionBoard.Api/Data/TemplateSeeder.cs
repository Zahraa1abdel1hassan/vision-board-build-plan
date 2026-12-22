using System.Reflection;
using System.Text.Json;
using VisionBoard.Api.DTOs;
using VisionBoard.Api.Entities;
using VisionBoard.Api.Services;

namespace VisionBoard.Api.Data;

public record BuiltInCategory(string Key, LocalizedText Name);

public record BuiltInTemplate(
    string Key, string Category, string ImageKey, int SortOrder, bool Featured, TemplateContent Content);

/// <summary>
/// Adds the built-in templates from Data/Templates. Existing ones are never changed, so an
/// administrator's edits are safe.
/// </summary>
public static class TemplateSeeder
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public static List<BuiltInCategory> ReadCategories() => Read<List<BuiltInCategory>>("_categories.json");

    public static List<BuiltInTemplate> ReadTemplates() =>
        [.. Assembly.GetManifestResourceNames()
            .Where(name => name.EndsWith(".json") && !name.EndsWith("_categories.json"))
            .Select(Read<BuiltInTemplate>).OrderBy(t => t.SortOrder)];

    public static void AddMissing(AppDbContext db)
    {
        var categories = db.TemplateCategories.ToDictionary(c => c.Key);
        foreach (var (item, index) in ReadCategories().Select((c, i) => (c, i)))
        {
            if (categories.ContainsKey(item.Key)) continue;
            categories[item.Key] = new TemplateCategory { Key = item.Key, Name = item.Name, SortOrder = index };
            db.TemplateCategories.Add(categories[item.Key]);
        }

        var now = DateTimeOffset.UtcNow;
        var existing = db.Templates.Select(t => t.Key).ToHashSet();
        foreach (var item in ReadTemplates().Where(t => !existing.Contains(t.Key)))
        {
            var version = item.Content.ToVersion(1, now);
            version.PublishedAtUtc = now;
            db.Templates.Add(new Template
            {
                Key = item.Key,
                Category = categories[item.Category],
                ImageKey = item.ImageKey,
                SortOrder = item.SortOrder,
                IsFeatured = item.Featured,
                IsPublished = true,
                CreatedAtUtc = now,
                Versions = [version],
            });
        }
        db.SaveChanges();
    }

    private static Assembly Assembly => typeof(TemplateSeeder).Assembly;

    private static T Read<T>(string name)
    {
        var resource = Assembly.GetManifestResourceNames().Single(n => n.EndsWith(name));
        using var stream = Assembly.GetManifestResourceStream(resource)!;
        return JsonSerializer.Deserialize<T>(stream, Json)
            ?? throw new InvalidOperationException($"{name} is empty.");
    }
}
