using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace VisionBoard.Api.Tests;

/// <summary>Tests start on Friday 15 January 2027 in Beirut.</summary>
[Collection(ApiCollection.Name)]
public class TrackingTests(ApiFactory factory) : IDisposable
{
    public void Dispose() => factory.Clock.Now = TestClock.Default;

    private sealed record Plan(ApiClient Client, Guid Board, Guid Task, string Name)
    {
        public Task<HttpResponseMessage> Complete(object? body = null) =>
            Client.PostAsync($"/api/tasks/{Task}/completions", body ?? new { });

        /// <summary>Needed after moving the clock, because the old session has expired by then.</summary>
        public async Task LoginAgain()
        {
            (await Client.LoginAsync(Name)).EnsureSuccessStatusCode();
            await Client.RefreshTokenAsync();
        }

        public Task<JsonElement> Today() => Client.GetJsonAsync($"/api/boards/{Board}/today");

        public async Task<JsonElement> Progress() =>
            (await Client.GetJsonAsync($"/api/boards/{Board}")).GetProperty("goals")[0].GetProperty("progress");
    }

    private async Task<Plan> PlanAsync(
        string frequency = "Weekly", int timesPerPeriod = 3, decimal? amount = null, decimal? numericTarget = null)
    {
        var client = factory.NewClient();
        var name = $"t{Guid.NewGuid():N}"[..20];
        await client.RegisterAndLoginAsync(name);
        var board = await SampleBoard.PostAsync(client, "/api/boards", SampleBoard.BoardBody());
        var goal = await SampleBoard.PostAsync(client, $"/api/boards/{board}/goals",
            new { title = "Goal", targetMonth = 10, numericTarget, unit = "pages" });
        var stage = await SampleBoard.PostAsync(client, $"/api/goals/{goal}/stages",
            new { title = "Stage", startMonth = 1, endMonth = 10 });
        var task = await SampleBoard.PostAsync(client, $"/api/stages/{stage}/tasks",
            new { title = "Task", durationMinutes = 20, frequency, timesPerPeriod, amount });
        return new Plan(client, board, task, name);
    }

    private static async Task AssertConflict(string code, HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Contains($"\"{code}\"", await response.Content.ReadAsStringAsync());
    }

    private static int Count(JsonElement today, string list) => today.GetProperty(list).GetArrayLength();

    [Fact]
    public async Task Task_leaves_today_at_its_quota_and_returns_after_undo()
    {
        var plan = await PlanAsync(timesPerPeriod: 2);
        var first = await plan.Today();
        Assert.Equal("2027-01-15", first.GetProperty("date").GetString());
        Assert.Equal(0, first.GetProperty("due")[0].GetProperty("done").GetInt32());
        Assert.Equal(2, first.GetProperty("due")[0].GetProperty("quota").GetInt32());

        (await plan.Complete()).EnsureSuccessStatusCode();
        Assert.Equal(1, (await plan.Today()).GetProperty("due")[0].GetProperty("done").GetInt32());
        var last = (await ApiClient.ReadAsync(await plan.Complete())).GetProperty("id").GetGuid();
        var full = await plan.Today();
        Assert.Equal((0, 2), (Count(full, "due"), Count(full, "completed")));
        await AssertConflict("quota_reached", await plan.Complete());

        var before = (await plan.Progress()).GetProperty("done").GetDecimal();
        (await plan.Client.DeleteAsync($"/api/completions/{last}")).EnsureSuccessStatusCode();
        var undone = await plan.Today();
        Assert.Equal((1, 1), (Count(undone, "due"), Count(undone, "completed")));
        Assert.Equal(before - 1, (await plan.Progress()).GetProperty("done").GetDecimal());
        Assert.Equal(HttpStatusCode.NotFound, (await plan.Client.DeleteAsync($"/api/completions/{last}")).StatusCode);
    }

    [Fact]
    public async Task Simultaneous_requests_cannot_pass_the_quota()
    {
        var plan = await PlanAsync("Monthly", 1);
        var statuses = (await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => plan.Complete())))
            .Select(r => r.StatusCode).ToList();
        Assert.Single(statuses, HttpStatusCode.Created);
        Assert.Equal(4, statuses.Count(s => s == HttpStatusCode.Conflict));
    }

    [Fact]
    public async Task Repeated_submissions_are_recorded_once()
    {
        var plan = await PlanAsync(timesPerPeriod: 3);
        var responses = await Task.WhenAll(plan.Complete(new { doneBefore = 0 }), plan.Complete(new { doneBefore = 0 }));
        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.Created);
        await AssertConflict("out_of_date", responses.Single(r => r.StatusCode != HttpStatusCode.Created));
        Assert.Equal(1, Count(await plan.Today(), "completed"));
        Assert.Equal(HttpStatusCode.Created, (await plan.Complete(new { doneBefore = 1 })).StatusCode);
    }

    [Fact]
    public async Task Todays_date_and_a_new_week_follow_the_users_time_zone()
    {
        var plan = await PlanAsync(timesPerPeriod: 1);
        factory.Clock.Now = DateTimeOffset.Parse("2027-01-17T21:59:00Z"); // Sunday 23:59 in Beirut
        (await plan.Complete()).EnsureSuccessStatusCode();
        Assert.Equal(0, Count(await plan.Today(), "due"));

        factory.Clock.Now = DateTimeOffset.Parse("2027-01-17T22:00:00Z"); // Monday
        var monday = await plan.Today();
        Assert.Equal("2027-01-18", monday.GetProperty("date").GetString());
        Assert.Equal((1, 0), (Count(monday, "due"), Count(monday, "completed")));
    }

    [Fact]
    public async Task Tasks_wait_for_the_year_and_the_stage()
    {
        var plan = await PlanAsync();
        foreach (var date in new[] { "2026-12-22", "2027-11-01", "2028-01-15" })
        {
            factory.Clock.Now = DateTimeOffset.Parse($"{date}T10:00:00Z");
            await plan.LoginAgain();
            Assert.Equal(0, Count(await plan.Today(), "due"));
            await AssertConflict("task_not_active", await plan.Complete());
        }
    }

    [Fact]
    public async Task Thirty_five_pages_a_month_add_up_through_the_year()
    {
        var plan = await PlanAsync("Monthly", 1, amount: 35, numericTarget: 350);
        foreach (var month in Enumerable.Range(1, 10))
        {
            factory.Clock.Now = new DateTimeOffset(2027, month, 20, 10, 0, 0, TimeSpan.Zero);
            await plan.LoginAgain();
            (await plan.Complete()).EnsureSuccessStatusCode();
            Assert.Equal(35 * month, (await plan.Progress()).GetProperty("done").GetDecimal());
        }
        Assert.Equal(1, (await plan.Progress()).GetProperty("ratio").GetDecimal());
    }

    [Fact]
    public async Task Archiving_a_task_keeps_recorded_progress()
    {
        var numeric = await PlanAsync("Monthly", 1, amount: 35, numericTarget: 350);
        (await numeric.Complete()).EnsureSuccessStatusCode();
        (await numeric.Client.DeleteAsync($"/api/tasks/{numeric.Task}")).EnsureSuccessStatusCode();
        Assert.Equal(35, (await numeric.Progress()).GetProperty("done").GetDecimal());
        var today = await numeric.Today();
        Assert.Equal((0, 1), (Count(today, "due"), Count(today, "completed")));
    }

    [Fact]
    public async Task Editing_a_task_does_not_rewrite_the_log()
    {
        var plan = await PlanAsync();
        (await plan.Complete(new { note = "calm" })).EnsureSuccessStatusCode();
        (await plan.Client.PutAsync($"/api/tasks/{plan.Task}",
            new { title = "Renamed", durationMinutes = 90, frequency = "Weekly", timesPerPeriod = 1 })).EnsureSuccessStatusCode();

        var entry = (await plan.Client.GetJsonAsync($"/api/boards/{plan.Board}/completions"))[0];
        Assert.Equal("Task", entry.GetProperty("taskTitle").GetString());
        Assert.Equal(20, entry.GetProperty("durationMinutes").GetInt32());
        Assert.Equal("Goal", entry.GetProperty("goalTitle").GetString());
        Assert.Equal("calm", entry.GetProperty("note").GetString());
    }

    [Fact]
    public async Task Daily_note_is_replaced_and_removed()
    {
        var plan = await PlanAsync();
        var url = $"/api/boards/{plan.Board}/notes";
        await Task.WhenAll(Enumerable.Range(0, 4).Select(async i =>
            (await plan.Client.PutAsync($"{url}/2027-01-15", new { text = $"n{i}" })).EnsureSuccessStatusCode()));
        Assert.Equal(1, (await plan.Client.GetJsonAsync(url)).GetArrayLength());

        (await plan.Client.PutAsync($"{url}/2027-01-15", new { text = " يوم هادئ " })).EnsureSuccessStatusCode();
        var note = (await plan.Client.GetJsonAsync(url))[0];
        Assert.Equal(("2027-01-15", "يوم هادئ"),
            (note.GetProperty("date").GetString(), note.GetProperty("text").GetString()));

        (await plan.Client.PutAsync($"{url}/2027-01-15", new { text = " " })).EnsureSuccessStatusCode();
        Assert.Equal(0, (await plan.Client.GetJsonAsync(url)).GetArrayLength());
        Assert.Equal(HttpStatusCode.BadRequest,
            (await plan.Client.PutAsync($"{url}/2027-01-16", new { text = "x" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await plan.Client.PutAsync($"{url}/2027-01-15", new { text = new string('x', 1001) })).StatusCode);
    }

    [Fact]
    public async Task Another_user_cannot_see_or_change_tracking()
    {
        var plan = await PlanAsync();
        var completion = (await ApiClient.ReadAsync(await plan.Complete())).GetProperty("id").GetGuid();
        var other = await factory.NewUserAsync();
        Task<HttpResponseMessage>[] attempts =
        [
            other.GetAsync($"/api/boards/{plan.Board}/today"),
            other.GetAsync($"/api/boards/{plan.Board}/notes"),
            other.PutAsync($"/api/boards/{plan.Board}/notes/2027-01-15", new { text = "x" }),
            other.PostAsync($"/api/tasks/{plan.Task}/completions", new { }),
            other.DeleteAsync($"/api/completions/{completion}"),
        ];
        Assert.All(await Task.WhenAll(attempts), r => Assert.Equal(HttpStatusCode.NotFound, r.StatusCode));
        Assert.Equal(1, Count(await plan.Today(), "completed"));
    }

    [Fact]
    public async Task Deleting_an_account_removes_its_notes()
    {
        var plan = await PlanAsync();
        (await plan.Client.PutAsync($"/api/boards/{plan.Board}/notes/2027-01-15", new { text = "x" })).EnsureSuccessStatusCode();
        await factory.WithDbAsync(async db =>
        {
            var owner = await db.Boards.Where(b => b.Id == plan.Board).Select(b => b.UserId).SingleAsync();
            await db.Users.Where(u => u.Id == owner).ExecuteDeleteAsync();
            Assert.False(await db.DailyNotes.AnyAsync(n => n.BoardId == plan.Board));
        });
    }
}
