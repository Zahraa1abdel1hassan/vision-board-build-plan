using System.Net;

namespace VisionBoard.Api.Tests;

[Collection(ApiCollection.Name)]
public class OwnershipTests(ApiFactory factory)
{
    [Fact]
    public async Task Another_users_resources_look_missing_on_every_endpoint()
    {
        var owner = await factory.NewUserAsync();
        var ids = await SampleBoard.CreateAsync(owner);
        var photo = (await ApiClient.ReadAsync(await owner.UploadAsync(TestImages.Create()))).GetProperty("id").GetGuid();
        var before = (await owner.GetJsonAsync($"/api/boards/{ids.Board}?includeArchived=true")).GetRawText();
        object board = SampleBoard.BoardBody(), goal = SampleBoard.GoalBody("hacked"),
            stage = SampleBoard.StageBody("hacked"), task = SampleBoard.TaskBody("hacked");

        (HttpMethod Method, string Url, object? Body)[] requests =
        [
            (HttpMethod.Get, $"/api/boards/{ids.Board}", null),
            (HttpMethod.Put, $"/api/boards/{ids.Board}", board),
            (HttpMethod.Delete, $"/api/boards/{ids.Board}", null),
            (HttpMethod.Post, $"/api/boards/{ids.Board}/goals", goal),
            (HttpMethod.Put, $"/api/boards/{ids.Board}/goals/order", new { ids = new[] { ids.Goal } }),
            (HttpMethod.Get, $"/api/boards/{ids.Board}/completions", null),
            (HttpMethod.Put, $"/api/goals/{ids.Goal}", goal),
            (HttpMethod.Delete, $"/api/goals/{ids.Goal}", null),
            (HttpMethod.Post, $"/api/goals/{ids.Goal}/restore", null),
            (HttpMethod.Post, $"/api/goals/{ids.Goal}/stages", stage),
            (HttpMethod.Put, $"/api/goals/{ids.Goal}/stages/order", new { ids = new[] { ids.Stage } }),
            (HttpMethod.Put, $"/api/stages/{ids.Stage}", stage),
            (HttpMethod.Delete, $"/api/stages/{ids.Stage}", null),
            (HttpMethod.Post, $"/api/stages/{ids.Stage}/restore", null),
            (HttpMethod.Post, $"/api/stages/{ids.Stage}/tasks", task),
            (HttpMethod.Put, $"/api/stages/{ids.Stage}/tasks/order", new { ids = new[] { ids.Task } }),
            (HttpMethod.Put, $"/api/tasks/{ids.Task}", task),
            (HttpMethod.Delete, $"/api/tasks/{ids.Task}", null),
            (HttpMethod.Post, $"/api/tasks/{ids.Task}/restore", null),
            (HttpMethod.Post, $"/api/tasks/{ids.Task}/completions", new { }),
            (HttpMethod.Put, $"/api/completions/{ids.Completion}", new { note = "hacked" }),
            (HttpMethod.Delete, $"/api/completions/{ids.Completion}", null),
            (HttpMethod.Get, $"/api/photos/{photo}", null),
            (HttpMethod.Delete, $"/api/photos/{photo}", null),
        ];

        var intruder = await factory.NewUserAsync();
        foreach (var (method, url, body) in requests)
        {
            var response = await intruder.SendAsync(method, url, body);
            Assert.True(response.StatusCode == HttpStatusCode.NotFound, $"{method} {url}: {(int)response.StatusCode}");
        }
        Assert.Empty((await intruder.GetJsonAsync("/api/boards")).EnumerateArray());
        Assert.Empty((await intruder.GetJsonAsync("/api/photos")).EnumerateArray());

        // Nothing changed, and the same reads work for the owner, so the 404s came from ownership.
        Assert.Equal(before, (await owner.GetJsonAsync($"/api/boards/{ids.Board}?includeArchived=true")).GetRawText());
        Assert.Equal(HttpStatusCode.OK, (await owner.GetAsync($"/api/photos/{photo}")).StatusCode);
    }

    [Fact]
    public async Task Another_users_photo_cannot_be_attached_through_a_request_body()
    {
        var owner = await factory.NewUserAsync();
        var photo = (await ApiClient.ReadAsync(await owner.UploadAsync(TestImages.Create()))).GetProperty("id").GetGuid();
        var intruder = await factory.NewUserAsync();
        var ids = await SampleBoard.CreateAsync(intruder);
        var stolen = SampleBoard.GoalBody(photoId: photo);

        Assert.Equal(HttpStatusCode.BadRequest,
            (await intruder.PostAsync($"/api/boards/{ids.Board}/goals", stolen)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await intruder.PutAsync($"/api/goals/{ids.Goal}", stolen)).StatusCode);

        var template = (await intruder.GetJsonAsync("/api/templates?language=en"))[0].GetProperty("id").GetGuid();
        var version = (await intruder.GetJsonAsync($"/api/templates/{template}?language=en")).GetProperty("versionId").GetGuid();
        Assert.Equal(HttpStatusCode.BadRequest, (await intruder.PostAsync($"/api/templates/{template}/apply", new
        {
            versionId = version, year = 2030, language = "en",
            content = new { title = "x", goals = new[] { new { title = "g", targetMonth = 1, photoId = photo, stages = Array.Empty<object>() } } },
        })).StatusCode);
    }

    [Theory]
    [InlineData("/api/boards")]
    [InlineData("/api/photos")]
    [InlineData("/api/templates")]
    public async Task Anonymous_visitors_get_401(string url) =>
        Assert.Equal(HttpStatusCode.Unauthorized, (await factory.NewClient().GetAsync(url)).StatusCode);
}
