using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace VisionBoard.Api.Tests;

/// <summary>A board with one goal, stage, task and completion.</summary>
public record SampleBoard(Guid Board, Guid Goal, Guid Stage, Guid Task, Guid Completion)
{
    public static object BoardBody(int year = 2027, bool isActive = true) => new { year, title = "عامي", isActive };
    public static object GoalBody(string title = "Goal", Guid? photoId = null) =>
        new { title, targetMonth = 10, numericTarget = 350, unit = "pages", photoId };
    public static object StageBody(string title = "Stage") => new { title, startMonth = 1, endMonth = 3 };
    public static object TaskBody(string title = "Task") =>
        new { title, durationMinutes = 20, frequency = "Monthly", timesPerPeriod = 1, amount = 35 };

    public static async Task<SampleBoard> CreateAsync(ApiClient client, int year = 2027)
    {
        var board = await PostAsync(client, "/api/boards", BoardBody(year));
        var goal = await PostAsync(client, $"/api/boards/{board}/goals", GoalBody());
        var stage = await PostAsync(client, $"/api/goals/{goal}/stages", StageBody());
        var task = await PostAsync(client, $"/api/stages/{stage}/tasks", TaskBody());
        var completion = await PostAsync(client, $"/api/tasks/{task}/completions", new { note = "first" });
        return new SampleBoard(board, goal, stage, task, completion);
    }

    public static async Task<Guid> PostAsync(ApiClient client, string url, object body)
    {
        var response = await client.PostAsync(url, body);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await ApiClient.ReadAsync(response)).GetProperty("id").GetGuid();
    }
}

[Collection(ApiCollection.Name)]
public class BoardTests(ApiFactory factory)
{
    private static async Task AssertStatus(HttpStatusCode expected, Task<HttpResponseMessage> request) =>
        Assert.Equal(expected, (await request).StatusCode);

    private static IEnumerable<string?> Titles(JsonElement items) =>
        items.EnumerateArray().Select(i => i.GetProperty("title").GetString());

    [Fact]
    public async Task Board_with_nested_content_can_be_created_read_and_updated()
    {
        var client = await factory.NewUserAsync();
        var ids = await SampleBoard.CreateAsync(client);

        var board = await client.GetJsonAsync($"/api/boards/{ids.Board}");
        var task = board.GetProperty("goals")[0].GetProperty("stages")[0].GetProperty("tasks")[0];
        Assert.Equal("عامي", board.GetProperty("title").GetString());
        Assert.Equal("Monthly", task.GetProperty("frequency").GetString());
        Assert.Equal(35, task.GetProperty("amount").GetDecimal());

        await AssertStatus(HttpStatusCode.OK, client.PutAsync($"/api/boards/{ids.Board}",
            new { year = 2028, title = "New title", quote = "  " }));
        await AssertStatus(HttpStatusCode.OK, client.PutAsync($"/api/goals/{ids.Goal}", SampleBoard.GoalBody("G2")));
        await AssertStatus(HttpStatusCode.OK, client.PutAsync($"/api/stages/{ids.Stage}", SampleBoard.StageBody("S2")));
        await AssertStatus(HttpStatusCode.OK, client.PutAsync($"/api/tasks/{ids.Task}", SampleBoard.TaskBody("T2")));

        board = await client.GetJsonAsync($"/api/boards/{ids.Board}");
        var goal = board.GetProperty("goals")[0];
        Assert.Equal(2028, board.GetProperty("year").GetInt32());
        Assert.Equal(JsonValueKind.Null, board.GetProperty("quote").ValueKind);
        Assert.Equal("G2", goal.GetProperty("title").GetString());
        Assert.Equal("S2", goal.GetProperty("stages")[0].GetProperty("title").GetString());
        Assert.Equal("T2", goal.GetProperty("stages")[0].GetProperty("tasks")[0].GetProperty("title").GetString());
    }

    [Fact]
    public async Task One_board_per_year_even_when_created_simultaneously()
    {
        var client = await factory.NewUserAsync();

        var responses = await Task.WhenAll(Enumerable.Range(0, 5)
            .Select(_ => client.PostAsync("/api/boards", SampleBoard.BoardBody())));

        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.Created);
        Assert.Equal(4, responses.Count(r => r.StatusCode == HttpStatusCode.Conflict));
        await AssertStatus(HttpStatusCode.Created, client.PostAsync("/api/boards", SampleBoard.BoardBody(2028)));
    }

    [Fact]
    public async Task Deleting_a_board_deactivates_it_and_keeps_everything()
    {
        var client = await factory.NewUserAsync();
        var ids = await SampleBoard.CreateAsync(client);

        await AssertStatus(HttpStatusCode.NoContent, client.DeleteAsync($"/api/boards/{ids.Board}"));
        Assert.False((await client.GetJsonAsync("/api/boards"))[0].GetProperty("isActive").GetBoolean());
        await AssertStatus(HttpStatusCode.Conflict, client.PostAsync($"/api/tasks/{ids.Task}/completions", new { }));

        await AssertStatus(HttpStatusCode.OK, client.PutAsync($"/api/boards/{ids.Board}", SampleBoard.BoardBody()));
        Assert.Single((await client.GetJsonAsync($"/api/boards/{ids.Board}")).GetProperty("goals").EnumerateArray());
    }

    [Theory]
    [InlineData("goals")]
    [InlineData("stages")]
    [InlineData("tasks")]
    public async Task Deleting_archives_and_keeps_completion_history(string kind)
    {
        var client = await factory.NewUserAsync();
        var ids = await SampleBoard.CreateAsync(client);
        var id = kind switch { "goals" => ids.Goal, "stages" => ids.Stage, _ => ids.Task };

        await AssertStatus(HttpStatusCode.NoContent, client.DeleteAsync($"/api/{kind}/{id}"));

        Assert.DoesNotContain(id.ToString(), (await client.GetJsonAsync($"/api/boards/{ids.Board}")).GetRawText());
        Assert.Contains(id.ToString(),
            (await client.GetJsonAsync($"/api/boards/{ids.Board}?includeArchived=true")).GetRawText());
        Assert.Single((await client.GetJsonAsync($"/api/boards/{ids.Board}/completions")).EnumerateArray());
        await AssertStatus(HttpStatusCode.Conflict, client.PostAsync($"/api/tasks/{ids.Task}/completions", new { }));

        await AssertStatus(HttpStatusCode.NoContent, client.PostAsync($"/api/{kind}/{id}/restore"));
        Assert.Contains(ids.Task.ToString(), (await client.GetJsonAsync($"/api/boards/{ids.Board}")).GetRawText());
    }

    [Fact]
    public async Task Reordering_needs_every_current_item_exactly_once()
    {
        var client = await factory.NewUserAsync();
        var ids = await SampleBoard.CreateAsync(client);
        var second = await SampleBoard.PostAsync(client, $"/api/boards/{ids.Board}/goals", SampleBoard.GoalBody("Second"));
        var secondStage = await SampleBoard.PostAsync(client, $"/api/goals/{ids.Goal}/stages", SampleBoard.StageBody("Second"));
        var secondTask = await SampleBoard.PostAsync(client, $"/api/stages/{ids.Stage}/tasks", SampleBoard.TaskBody("Second"));
        var url = $"/api/boards/{ids.Board}/goals/order";

        await AssertStatus(HttpStatusCode.BadRequest, client.PutAsync(url, new { ids = new[] { second } }));
        await AssertStatus(HttpStatusCode.BadRequest, client.PutAsync(url, new { ids = new[] { second, second } }));
        await AssertStatus(HttpStatusCode.BadRequest, client.PutAsync(url, new { ids = new[] { second, Guid.NewGuid() } }));
        await AssertStatus(HttpStatusCode.NoContent, client.PutAsync(url, new { ids = new[] { second, ids.Goal } }));
        await AssertStatus(HttpStatusCode.NoContent, client.PutAsync(
            $"/api/goals/{ids.Goal}/stages/order", new { ids = new[] { secondStage, ids.Stage } }));
        await AssertStatus(HttpStatusCode.NoContent, client.PutAsync(
            $"/api/stages/{ids.Stage}/tasks/order", new { ids = new[] { secondTask, ids.Task } }));

        var goals = (await client.GetJsonAsync($"/api/boards/{ids.Board}")).GetProperty("goals");
        var stages = goals[1].GetProperty("stages");
        Assert.Equal(["Second", "Goal"], Titles(goals));
        Assert.Equal(["Second", "Stage"], Titles(stages));
        Assert.Equal(["Second", "Task"], Titles(stages[1].GetProperty("tasks")));
    }

    [Fact]
    public async Task Completions_can_be_created_filtered_edited_and_undone()
    {
        var client = await factory.NewUserAsync();
        var ids = await SampleBoard.CreateAsync(client);
        var url = $"/api/boards/{ids.Board}/completions";

        var completion = (await client.GetJsonAsync(url))[0];
        Assert.Equal(35, completion.GetProperty("amount").GetDecimal()); // the task's default
        Assert.Equal("first", completion.GetProperty("note").GetString());

        var date = completion.GetProperty("userLocalDate").GetDateTime();
        Assert.Single((await client.GetJsonAsync($"{url}?from={date:yyyy-MM-dd}&to={date:yyyy-MM-dd}")).EnumerateArray());
        Assert.Empty((await client.GetJsonAsync($"{url}?from={date.AddDays(1):yyyy-MM-dd}")).EnumerateArray());

        await AssertStatus(HttpStatusCode.OK,
            client.PutAsync($"/api/completions/{ids.Completion}", new { amount = 12.5, note = "edited" }));
        Assert.Equal(12.5m, (await client.GetJsonAsync(url))[0].GetProperty("amount").GetDecimal());

        await AssertStatus(HttpStatusCode.NoContent, client.DeleteAsync($"/api/completions/{ids.Completion}"));
        Assert.Empty((await client.GetJsonAsync(url)).EnumerateArray());
    }

    [Fact]
    public async Task Invalid_content_is_rejected()
    {
        var client = await factory.NewUserAsync();
        var ids = await SampleBoard.CreateAsync(client);

        await AssertStatus(HttpStatusCode.BadRequest, client.PostAsync("/api/boards", new { year = 1, title = "x" }));
        await AssertStatus(HttpStatusCode.BadRequest,
            client.PostAsync($"/api/boards/{ids.Board}/goals", new { title = " ", targetMonth = 1 }));
        await AssertStatus(HttpStatusCode.BadRequest,
            client.PostAsync($"/api/goals/{ids.Goal}/stages", new { title = "x", startMonth = 5, endMonth = 2 }));
        await AssertStatus(HttpStatusCode.BadRequest, client.PostAsync($"/api/stages/{ids.Stage}/tasks",
            new { title = "x", durationMinutes = 5, frequency = "Daily" }));
    }

    [Fact]
    public async Task Changes_without_an_antiforgery_token_are_rejected()
    {
        var client = await factory.NewUserAsync();
        await AssertStatus(HttpStatusCode.BadRequest,
            client.PostAsync("/api/boards", SampleBoard.BoardBody(), sendToken: false));
    }

    [Fact]
    public async Task Deleting_an_account_removes_all_of_its_rows()
    {
        var client = await factory.NewUserAsync();
        var photo = (await ApiClient.ReadAsync(await client.UploadAsync(TestImages.Create()))).GetProperty("id").GetGuid();
        var ids = await SampleBoard.CreateAsync(client);
        await AssertStatus(HttpStatusCode.OK,
            client.PutAsync($"/api/goals/{ids.Goal}", SampleBoard.GoalBody(photoId: photo)));

        await factory.WithDbAsync(async db =>
        {
            var owner = await db.Boards.Where(b => b.Id == ids.Board).Select(b => b.UserId).SingleAsync();
            await db.Users.Where(u => u.Id == owner).ExecuteDeleteAsync();
            Assert.False(await db.Completions.AnyAsync(c => c.Id == ids.Completion));
            Assert.False(await db.Photos.AnyAsync(p => p.Id == photo));
        });
    }
}
