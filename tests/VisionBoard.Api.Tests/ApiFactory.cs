using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VisionBoard.Api.Data;

namespace VisionBoard.Api.Tests;

/// <summary>Runs the API against a throwaway LocalDB database built by the real migrations.</summary>
public class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly string databaseName = $"VisionBoard_Test_{Guid.NewGuid():N}";

    public string PhotoFolder { get; } = Path.Combine(Path.GetTempPath(), $"VisionBoard_Test_{Guid.NewGuid():N}");

    /// <summary>A Friday in the first stage of the sample board, unless a test changes it.</summary>
    public TestClock Clock { get; } = new();

    protected virtual int AttemptsPerMinute => 100_000;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Default",
            $@"Server=(localdb)\MSSQLLocalDB;Database={databaseName};Integrated Security=true;TrustServerCertificate=true;Connect Timeout=60");
        builder.UseSetting("Auth:AttemptsPerMinute", AttemptsPerMinute.ToString());
        builder.UseSetting("Photos:StoragePath", PhotoFolder);
        builder.ConfigureTestServices(services => services.AddSingleton<TimeProvider>(Clock));
    }

    public async Task InitializeAsync() => await WithDbAsync(db => db.Database.MigrateAsync());

    async Task IAsyncLifetime.DisposeAsync()
    {
        await WithDbAsync(db => db.Database.EnsureDeletedAsync());
        await DisposeAsync();
        if (Directory.Exists(PhotoFolder)) Directory.Delete(PhotoFolder, recursive: true);
    }

    public async Task WithServiceAsync<T>(Func<T, Task> action) where T : notnull
    {
        using var scope = Services.CreateScope();
        await action(scope.ServiceProvider.GetRequiredService<T>());
    }

    /// <summary>A new account, already logged in.</summary>
    public async Task<ApiClient> NewUserAsync()
    {
        var client = NewClient();
        await client.RegisterAndLoginAsync($"u{Guid.NewGuid():N}"[..20]);
        return client;
    }

    public async Task WithDbAsync(Func<AppDbContext, Task> action)
    {
        using var scope = Services.CreateScope();
        await action(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }

    public ApiClient NewClient()
    {
        var cookies = new CookieJar();
        // HTTPS, because cookies are Secure outside development.
        var http = CreateDefaultClient(new Uri("https://localhost"), cookies);
        return new ApiClient(http, cookies);
    }
}

public class TestClock : TimeProvider
{
    public static readonly DateTimeOffset Default = new(2027, 1, 15, 10, 0, 0, TimeSpan.Zero);

    public DateTimeOffset Now { get; set; } = Default;

    public override DateTimeOffset GetUtcNow() => Now;
}

/// <summary>Lets test classes share one seeded database. Each test uses its own accounts.</summary>
[CollectionDefinition(Name)]
public class ApiCollection : ICollectionFixture<ApiFactory>
{
    public const string Name = "api";
}

public class RateLimitedApiFactory : ApiFactory
{
    protected override int AttemptsPerMinute => 3;
}

/// <summary>Keeps cookies like a browser while leaving them inspectable.</summary>
public class CookieJar : DelegatingHandler
{
    public System.Net.CookieContainer Container { get; } = new();

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        var header = Container.GetCookieHeader(request.RequestUri!);
        if (header.Length > 0) request.Headers.Add("Cookie", header);
        var response = await base.SendAsync(request, ct);
        if (response.Headers.TryGetValues("Set-Cookie", out var values))
            foreach (var value in values) Container.SetCookies(request.RequestUri!, value);
        return response;
    }
}

public class ApiClient(HttpClient http, CookieJar cookies)
{
    public const string Password = "correct horse 27";

    public string? Cookie(string name) =>
        cookies.Container.GetCookies(new Uri("https://localhost"))[name]?.Value;

    public Task<HttpResponseMessage> GetAsync(string url) => http.GetAsync(url);

    public async Task RefreshTokenAsync() =>
        (await http.GetAsync("/api/auth/antiforgery")).EnsureSuccessStatusCode();

    /// <summary>Posts with the current XSRF-TOKEN cookie echoed in the header, as Angular does.</summary>
    public Task<HttpResponseMessage> PostAsync(string url, object? body = null, bool sendToken = true) =>
        SendAsync(HttpMethod.Post, url, body, sendToken);

    public Task<HttpResponseMessage> PutAsync(string url, object body) => SendAsync(HttpMethod.Put, url, body);

    public Task<HttpResponseMessage> DeleteAsync(string url) => SendAsync(HttpMethod.Delete, url);

    public Task<HttpResponseMessage> UploadAsync(
        byte[] bytes, string fileName = "photo.jpg", string contentType = "image/jpeg")
    {
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new(contentType);
        return SendAsync(HttpMethod.Post, "/api/photos",
            new MultipartFormDataContent { { file, "file", fileName } });
    }

    public async Task<JsonElement> GetJsonAsync(string url) => await ReadAsync(await GetAsync(url));

    /// <summary>Fails with the response body when the request was not successful.</summary>
    public static async Task<JsonElement> ReadAsync(HttpResponseMessage response)
    {
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"{(int)response.StatusCode}: {text}");
        return JsonDocument.Parse(text).RootElement;
    }

    public async Task<HttpResponseMessage> SendAsync(
        HttpMethod method, string url, object? body = null, bool sendToken = true)
    {
        var request = new HttpRequestMessage(method, url)
        {
            Content = body as HttpContent ?? (body is null ? null : JsonContent.Create(body)),
        };
        if (sendToken && Cookie("XSRF-TOKEN") is { } token)
            request.Headers.Add("X-XSRF-TOKEN", Uri.UnescapeDataString(token));
        return await http.SendAsync(request);
    }

    public static object Registration(string name, string? email = null, string password = Password) => new
    {
        email = email ?? $"{name}@example.com", username = name, displayName = "Test", password,
        preferredLanguage = "ar", timeZone = "Asia/Beirut",
    };

    public async Task<HttpResponseMessage> RegisterAsync(string name, string? email = null)
    {
        await RefreshTokenAsync();
        return await PostAsync("/api/auth/register", Registration(name, email));
    }

    public async Task<HttpResponseMessage> LoginAsync(
        string identifier, string password = Password, bool rememberMe = false)
    {
        await RefreshTokenAsync();
        return await PostAsync("/api/auth/login", new { identifier, password, rememberMe });
    }

    public async Task RegisterAndLoginAsync(string name)
    {
        (await RegisterAsync(name)).EnsureSuccessStatusCode();
        (await LoginAsync(name)).EnsureSuccessStatusCode();
        await RefreshTokenAsync();
    }
}
