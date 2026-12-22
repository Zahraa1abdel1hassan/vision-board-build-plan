using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using VisionBoard.Api.Data;
using VisionBoard.Api.DTOs;
using VisionBoard.Api.Middleware;
using VisionBoard.Api.Services;

namespace VisionBoard.Api.Tests;

[Collection(ApiCollection.Name)]
public class TemplateTests(ApiFactory factory)
{
    private static async Task<List<string>> KeysAsync(ApiClient client, string query) =>
        [.. (await client.GetJsonAsync($"/api/templates?{query}")).EnumerateArray()
            .Select(t => t.GetProperty("key").GetString()!)];

    private static async Task<JsonElement> PreviewAsync(ApiClient client, string key, string language = "en")
    {
        var template = (await client.GetJsonAsync($"/api/templates?language={language}")).EnumerateArray()
            .Single(t => t.GetProperty("key").GetString() == key);
        return await client.GetJsonAsync($"/api/templates/{template.GetProperty("id").GetGuid()}?language={language}");
    }

    private static Task<HttpResponseMessage> ApplyAsync(
        ApiClient client, JsonElement preview, int year = 2027, JsonNode? content = null, bool replaceExisting = false) =>
        client.PostAsync($"/api/templates/{preview.GetProperty("id").GetGuid()}/apply", new
        {
            versionId = preview.GetProperty("versionId").GetGuid(),
            year,
            language = preview.GetProperty("language").GetString(),
            content,
            replaceExisting,
        });

    private static JsonNode ContentOf(JsonElement preview) =>
        JsonNode.Parse(preview.GetProperty("content").GetRawText())!;

    [Fact]
    public async Task Gallery_lists_and_filters_templates()
    {
        var client = await factory.NewUserAsync();
        var all = await KeysAsync(client, "language=ar");

        Assert.Equal(TemplateSeeder.ReadTemplates().Select(t => t.Key), all.Where(k => !k.StartsWith("test-")));
        Assert.Equal(["my-2027-vision"], await KeysAsync(client, "language=ar&category=yearly-vision"));
        Assert.Equal(5, (await KeysAsync(client, "language=en&featured=true")).Count);
        Assert.Contains("travel-adventures", await KeysAsync(client, "language=en&search=TRIPS"));
        // Typed without the hamza and vowel marks that the stored text has.
        Assert.Contains("financial-freedom", await KeysAsync(client, "language=ar&search=" + Uri.EscapeDataString("طواري")));
        Assert.Contains("career-financial-growth", await KeysAsync(client, "language=ar&search=" + Uri.EscapeDataString("اقوى ودخل اعلى")));
        Assert.Empty(await KeysAsync(client, "language=en&search=" + Uri.EscapeDataString("%")));
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync("/api/templates?language=fr")).StatusCode);

        var categories = await client.GetJsonAsync("/api/templates/categories?language=ar");
        Assert.Equal("رؤية سنوية", categories[0].GetProperty("name").GetString());
        Assert.Equal(5, categories.GetArrayLength());

        var first = (await client.GetJsonAsync("/api/templates?language=ar"))[0];
        Assert.Equal((5, 11, 22), (first.GetProperty("goalCount").GetInt32(),
            first.GetProperty("stageCount").GetInt32(), first.GetProperty("taskCount").GetInt32()));
    }

    [Fact]
    public async Task Preview_changes_nothing()
    {
        var client = await factory.NewUserAsync();
        var preview = await PreviewAsync(client, "my-2027-vision", "ar");
        Assert.Equal("حديث شريف", preview.GetProperty("content").GetProperty("quoteSource").GetString());
        Assert.Empty((await client.GetJsonAsync("/api/boards")).EnumerateArray());
    }

    [Theory]
    [InlineData("ar")]
    [InlineData("en")]
    public async Task Every_template_applies_completely(string language)
    {
        var client = await factory.NewUserAsync();
        var year = 2030;
        foreach (var key in TemplateSeeder.ReadTemplates().Select(t => t.Key))
        {
            var preview = await PreviewAsync(client, key, language);
            var board = await ApiClient.ReadAsync(await ApplyAsync(client, preview, year++));

            var expected = preview.GetProperty("content");
            Assert.Equal(expected.GetProperty("title").GetString(), board.GetProperty("title").GetString());
            Assert.Equal(Outline(expected), Outline(board));
        }

        static string Outline(JsonElement board) => string.Join("\n",
            from g in board.GetProperty("goals").EnumerateArray()
            from s in g.GetProperty("stages").EnumerateArray()
            from t in s.GetProperty("tasks").EnumerateArray()
            select string.Join("|", g.GetProperty("title"), g.GetProperty("targetMonth"), g.GetProperty("imageKey"),
                s.GetProperty("title"), s.GetProperty("startMonth"), s.GetProperty("expectedOutcome"),
                t.GetProperty("title"), t.GetProperty("frequency"), t.GetProperty("durationMinutes")));
    }

    [Fact]
    public async Task Customized_content_is_used_and_the_template_stays_the_same()
    {
        var client = await factory.NewUserAsync();
        var preview = await PreviewAsync(client, "gratitude-balance");
        var content = ContentOf(preview);
        content["title"] = "My own title";
        content["goals"]!.AsArray().RemoveAt(2);
        content["goals"]![0]!["targetMonth"] = 11;
        content["goals"]![0]!["stages"]![0]!["tasks"]![0]!["durationMinutes"] = 7;

        var board = await ApiClient.ReadAsync(await ApplyAsync(client, preview, content: content));
        var goal = board.GetProperty("goals")[0];
        (await client.PutAsync($"/api/goals/{goal.GetProperty("id").GetGuid()}", SampleBoard.GoalBody("Changed later")))
            .EnsureSuccessStatusCode();

        Assert.Equal("My own title", board.GetProperty("title").GetString());
        Assert.Equal(2, board.GetProperty("goals").GetArrayLength());
        Assert.Equal(11, goal.GetProperty("targetMonth").GetInt32());
        Assert.Equal(7, goal.GetProperty("stages")[0].GetProperty("tasks")[0].GetProperty("durationMinutes").GetInt32());
        Assert.Equal(preview.GetRawText(), (await PreviewAsync(client, "gratitude-balance")).GetRawText());
    }

    [Fact]
    public async Task Invalid_customized_content_creates_nothing()
    {
        var client = await factory.NewUserAsync();
        var preview = await PreviewAsync(client, "gratitude-balance");
        var badTask = ContentOf(preview);
        badTask["goals"]![2]!["stages"]![1]!["tasks"]![0]!["durationMinutes"] = 0;
        var nullGoal = ContentOf(preview);
        nullGoal["goals"]!.AsArray().Add(null);

        Assert.Equal(HttpStatusCode.BadRequest, (await ApplyAsync(client, preview, content: badTask)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await ApplyAsync(client, preview, content: nullGoal)).StatusCode);
        Assert.Empty((await client.GetJsonAsync("/api/boards")).EnumerateArray());
    }

    [Fact]
    public async Task Existing_board_is_replaced_only_when_confirmed_and_history_survives()
    {
        var client = await factory.NewUserAsync();
        var ids = await SampleBoard.CreateAsync(client);
        var preview = await PreviewAsync(client, "travel-adventures");

        Assert.Equal(HttpStatusCode.Conflict, (await ApplyAsync(client, preview)).StatusCode);
        Assert.Equal("عامي", (await client.GetJsonAsync($"/api/boards/{ids.Board}")).GetProperty("title").GetString());

        var board = await ApiClient.ReadAsync(await ApplyAsync(client, preview, replaceExisting: true));

        Assert.Equal(ids.Board, board.GetProperty("id").GetGuid());
        Assert.Equal(3, board.GetProperty("goals").GetArrayLength());
        Assert.Single((await client.GetJsonAsync($"/api/boards/{ids.Board}/completions")).EnumerateArray());
        Assert.Contains(ids.Goal.ToString(),
            (await client.GetJsonAsync($"/api/boards/{ids.Board}?includeArchived=true")).GetRawText());
    }

    [Fact]
    public async Task Simultaneous_applies_create_one_board()
    {
        var client = await factory.NewUserAsync();
        var preview = await PreviewAsync(client, "travel-adventures");

        var responses = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => ApplyAsync(client, preview)));

        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.Created);
        Assert.Equal(3, responses.Count(r => r.StatusCode == HttpStatusCode.Conflict));
        var board = (await client.GetJsonAsync("/api/boards")).EnumerateArray().Single().GetProperty("id").GetGuid();
        Assert.Equal(3, (await client.GetJsonAsync($"/api/boards/{board}")).GetProperty("goals").GetArrayLength());
    }

    [Fact]
    public async Task Simultaneous_replacements_leave_one_active_set_of_goals()
    {
        var client = await factory.NewUserAsync();
        var ids = await SampleBoard.CreateAsync(client);
        var preview = await PreviewAsync(client, "travel-adventures");

        var responses = await Task.WhenAll(Enumerable.Range(0, 4)
            .Select(_ => ApplyAsync(client, preview, replaceExisting: true)));

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.Created, r.StatusCode));
        Assert.Equal(3, (await client.GetJsonAsync($"/api/boards/{ids.Board}")).GetProperty("goals").GetArrayLength());
    }

    [Fact]
    public async Task Published_versions_are_frozen_and_boards_do_not_follow_new_ones()
    {
        var client = await factory.NewUserAsync();
        var key = $"test-{Guid.NewGuid():N}";
        var content = TemplateSeeder.ReadTemplates().Single(t => t.Key == "travel-adventures").Content;
        Guid id = default;
        async Task Author(Func<ITemplateAuthoringService, Task> action) =>
            await factory.WithServiceAsync(action);

        await Author(async a => id = await a.CreateAsync(key, "learning", "books", content, default));
        Assert.DoesNotContain(key, await KeysAsync(client, "language=en"));
        await Author(a => a.PublishAsync(id, default));
        var first = await PreviewAsync(client, key);
        var oldBoard = await ApiClient.ReadAsync(await ApplyAsync(client, first, 2027));

        content.Goals[0].Title.En = "Draft title";
        await Author(async a => Assert.Equal(2, await a.SaveDraftAsync(id, content, default)));
        content.Goals[0].Title.En = "Version two title";
        await Author(async a => Assert.Equal(2, await a.SaveDraftAsync(id, content, default))); // same draft
        Assert.Equal(first.GetRawText(), (await PreviewAsync(client, key)).GetRawText());

        await Author(a => a.PublishAsync(id, default));
        var second = await PreviewAsync(client, key);
        var newBoard = await ApiClient.ReadAsync(await ApplyAsync(client, second, 2028));
        var fromOldPreview = await ApiClient.ReadAsync(await ApplyAsync(client, first, 2029));

        string? FirstGoal(JsonElement board) => board.GetProperty("goals")[0].GetProperty("title").GetString();
        var oldTitle = FirstGoal(oldBoard);
        Assert.Equal(2, second.GetProperty("versionNumber").GetInt32());
        Assert.Equal("Version two title", FirstGoal(newBoard));
        Assert.Equal(oldTitle, FirstGoal(fromOldPreview));
        Assert.Equal(oldTitle, FirstGoal(await client.GetJsonAsync($"/api/boards/{oldBoard.GetProperty("id").GetGuid()}")));

        await Author(a => a.UnpublishAsync(id, default));
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/templates/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await ApplyAsync(client, second, 2031)).StatusCode);
    }

    [Fact]
    public async Task Incomplete_template_cannot_be_saved()
    {
        var content = TemplateSeeder.ReadTemplates()[0].Content;
        content.Goals[0].Stages[0].Tasks.Clear();
        await factory.WithServiceAsync<ITemplateAuthoringService>(async authoring =>
        {
            var error = await Assert.ThrowsAsync<ApiException>(() =>
                authoring.CreateAsync("test-incomplete", "learning", "books", content, default));
            Assert.Equal("template_incomplete", error.Code);
        });
    }

    [Fact]
    public async Task Seeding_again_adds_nothing_and_keeps_edits()
    {
        await factory.WithDbAsync(async db =>
        {
            var template = await db.Templates.SingleAsync(t => t.Key == "health-wellness");
            var before = await db.Templates.CountAsync(t => !t.Key.StartsWith("test-"));
            template.SortOrder = 2;
            template.IsFeatured = false;
            await db.SaveChangesAsync();
            TemplateSeeder.AddMissing(db);
            await db.Entry(template).ReloadAsync();
            Assert.False(template.IsFeatured);
            Assert.Equal(before, await db.Templates.CountAsync(t => !t.Key.StartsWith("test-")));
            template.IsFeatured = true;
            await db.SaveChangesAsync();
        });
    }

    [Fact]
    public async Task Different_users_can_start_their_notebooks_at_the_same_moment()
    {
        for (var round = 0; round < 3; round++)
        {
            var clients = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => factory.NewUserAsync()));
            var preview = await PreviewAsync(clients[0], "my-2027-vision", "ar");
            var responses = await Task.WhenAll(clients.Select(c => ApplyAsync(c, preview)));
            Assert.All(responses, r => Assert.Equal(HttpStatusCode.Created, r.StatusCode));
        }
    }
}

/// <summary>Uses its own database because it adds a constraint that breaks inserts.</summary>
public class TemplateRollbackTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Database_failure_while_applying_leaves_no_partial_board(bool replacing)
    {
        const string poison = "makes the insert fail";
        await factory.WithDbAsync(db => db.Database.ExecuteSqlRawAsync(
            "IF OBJECT_ID('CK_Test') IS NULL ALTER TABLE Tasks ADD CONSTRAINT CK_Test CHECK (Title <> 'makes the insert fail')"));
        var client = await factory.NewUserAsync();
        var original = replacing ? await SampleBoard.CreateAsync(client) : null;
        var before = original is null ? null : (await client.GetJsonAsync($"/api/boards/{original.Board}")).GetRawText();
        var counts = await CountsAsync();

        var template = (await client.GetJsonAsync("/api/templates?language=en"))[0].GetProperty("id").GetGuid();
        var preview = await client.GetJsonAsync($"/api/templates/{template}?language=en");
        var content = JsonNode.Parse(preview.GetProperty("content").GetRawText())!;
        content["goals"]![4]!["stages"]![1]!["tasks"]![1]!["title"] = poison;

        // An unexpected database error reaches the client as a 500 without details.
        var response = await client.PostAsync($"/api/templates/{template}/apply", new
        {
            versionId = preview.GetProperty("versionId").GetGuid(), year = 2027, language = "en", content,
            replaceExisting = replacing,
        });

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.DoesNotContain("CK_Test", await response.Content.ReadAsStringAsync());
        Assert.Equal(counts, await CountsAsync());
        if (original is not null)
            Assert.Equal(before, (await client.GetJsonAsync($"/api/boards/{original.Board}")).GetRawText());
    }

    private async Task<(int, int, int, int)> CountsAsync()
    {
        (int, int, int, int) counts = default;
        await factory.WithDbAsync(async db => counts = (await db.Boards.CountAsync(), await db.Goals.CountAsync(),
            await db.Stages.CountAsync(), await db.Tasks.CountAsync()));
        return counts;
    }
}
