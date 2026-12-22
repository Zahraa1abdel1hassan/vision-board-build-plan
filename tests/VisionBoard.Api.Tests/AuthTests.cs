using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace VisionBoard.Api.Tests;

public class AuthTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private static string NewName() => $"u{Guid.NewGuid():N}"[..20];

    [Fact]
    public async Task Migrations_leave_no_pending_model_changes() => await factory.WithDbAsync(async db =>
    {
        Assert.Empty(await db.Database.GetPendingMigrationsAsync());
        Assert.False(db.Database.HasPendingModelChanges());
    });

    [Fact]
    public async Task Register_creates_the_user_without_signing_in()
    {
        var client = factory.NewClient();
        var name = NewName();

        var response = await client.RegisterAsync(name);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);
        await factory.WithDbAsync(async db =>
        {
            var user = await db.Users.SingleAsync(u => u.UserName == name);
            Assert.Equal("Asia/Beirut", user.TimeZone);
            Assert.NotEqual(ApiClient.Password, user.PasswordHash);
        });
    }

    [Theory]
    [InlineData("plain")]
    [InlineData("o'brien")]
    [InlineData("a&b/c=d")]
    [InlineData("زهرة")]
    public async Task Username_is_optional_and_login_then_uses_the_email(string prefix)
    {
        var client = factory.NewClient();
        var email = $"{prefix}{NewName()}@example.com";
        await client.RefreshTokenAsync();

        var response = await client.PostAsync("/api/auth/register",
            new { email, displayName = "زهرة", password = ApiClient.Password, preferredLanguage = "ar" });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.LoginAsync(email)).StatusCode);
    }

    [Fact]
    public async Task Register_ignores_privileged_fields()
    {
        var client = factory.NewClient();
        var name = NewName();
        await client.RefreshTokenAsync();

        var response = await client.PostAsync("/api/auth/register", new
        {
            email = $"{name}@example.com", username = name, displayName = "x", password = ApiClient.Password,
            preferredLanguage = "en", role = "Admin", roles = new[] { "Admin" }, isDisabled = true,
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        await factory.WithDbAsync(async db =>
        {
            var user = await db.Users.SingleAsync(u => u.UserName == name);
            Assert.False(user.IsDisabled);
            Assert.False(await db.UserRoles.AnyAsync(r => r.UserId == user.Id));
        });
    }

    [Fact]
    public async Task Language_is_saved_for_the_signed_in_user_only()
    {
        var client = await factory.NewUserAsync();
        var other = await factory.NewUserAsync();
        var before = (await other.GetJsonAsync("/api/auth/me")).GetProperty("preferredLanguage").GetString();
        var wanted = before == "ar" ? "en" : "ar";

        var response = await client.PutAsync("/api/auth/me/language", new { language = wanted });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(wanted, (await client.GetJsonAsync("/api/auth/me")).GetProperty("preferredLanguage").GetString());
        Assert.Equal(before, (await other.GetJsonAsync("/api/auth/me")).GetProperty("preferredLanguage").GetString());
    }

    [Fact]
    public async Task Language_must_be_supported_and_needs_a_login()
    {
        var client = await factory.NewUserAsync();
        Assert.Equal(HttpStatusCode.BadRequest,
            (await client.PutAsync("/api/auth/me/language", new { language = "fr" })).StatusCode);

        var guest = factory.NewClient();
        await guest.RefreshTokenAsync();
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await guest.PutAsync("/api/auth/me/language", new { language = "en" })).StatusCode);
    }

    [Fact]
    public async Task Duplicate_email_and_duplicate_username_get_the_same_rejection()
    {
        var client = factory.NewClient();
        var name = NewName();
        (await client.RegisterAsync(name)).EnsureSuccessStatusCode();

        var sameEmail = await client.RegisterAsync(NewName(), $"{name.ToUpperInvariant()}@example.com");
        var sameUsername = await client.RegisterAsync(name, $"{NewName()}@example.com");

        Assert.Equal(HttpStatusCode.Conflict, sameEmail.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, sameUsername.StatusCode);
        Assert.Equal(await TitleOf(sameEmail), await TitleOf(sameUsername));
    }

    [Fact]
    public async Task Concurrent_registrations_with_one_email_create_one_account()
    {
        var email = $"{NewName()}@example.com";

        var responses = await Task.WhenAll(Enumerable.Range(0, 6)
            .Select(_ => factory.NewClient().RegisterAsync(NewName(), email)));

        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.Created);
        Assert.Equal(5, responses.Count(r => r.StatusCode == HttpStatusCode.Conflict));
    }

    [Fact]
    public async Task Weak_password_is_rejected_with_a_password_error()
    {
        var client = factory.NewClient();
        await client.RefreshTokenAsync();

        var response = await client.PostAsync("/api/auth/register",
            ApiClient.Registration(NewName(), password: "aaaaaaaaaaaa"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("PasswordRequiresUniqueChars",
            body.GetProperty("errors").GetProperty("Password")[0].GetString());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Login_works_with_username_or_email_and_the_session_persists(bool useEmail)
    {
        var client = factory.NewClient();
        var name = NewName();
        await client.RegisterAsync(name);

        var login = await client.LoginAsync(useEmail ? $"{name}@example.com" : name);

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        for (var i = 0; i < 2; i++)
        {
            var me = await client.GetAsync("/api/auth/me");
            Assert.Equal(HttpStatusCode.OK, me.StatusCode);
            var body = await me.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal(name, body.GetProperty("username").GetString());
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Auth_cookie_is_protected_and_persistent_only_when_asked(bool rememberMe)
    {
        var client = factory.NewClient();
        var name = NewName();
        await client.RegisterAsync(name);

        var login = await client.LoginAsync(name, rememberMe: rememberMe);

        var cookie = login.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith("VisionBoard.Auth=")).ToLowerInvariant();
        Assert.Contains("httponly", cookie);
        Assert.Contains("secure", cookie);
        Assert.Contains("samesite=lax", cookie);
        Assert.Equal(rememberMe, cookie.Contains("expires="));
        Assert.DoesNotContain("token", await login.Content.ReadAsStringAsync(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Every_login_failure_looks_the_same()
    {
        var client = factory.NewClient();
        string wrongPassword = NewName(), disabled = NewName(), locked = NewName();
        foreach (var name in new[] { wrongPassword, disabled, locked }) await client.RegisterAsync(name);
        await factory.WithDbAsync(db => db.Users.Where(u => u.UserName == disabled)
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.IsDisabled, true)));
        for (var i = 0; i < 5; i++) await client.LoginAsync(locked, "wrong password");

        var responses = new[]
        {
            await client.LoginAsync(NewName()),
            await client.LoginAsync(wrongPassword, "wrong password"),
            await client.LoginAsync(disabled),
            await client.LoginAsync(locked), // correct password, but locked out
        };

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.Unauthorized, r.StatusCode));
        var titles = await Task.WhenAll(responses.Select(TitleOf));
        Assert.Single(titles.Distinct());
        Assert.All(responses, r => Assert.DoesNotContain(
            r.Headers.TryGetValues("Set-Cookie", out var c) ? c : [], v => v.StartsWith("VisionBoard.Auth=")));
    }

    [Fact]
    public async Task Disabling_a_user_ends_the_current_session()
    {
        var client = factory.NewClient();
        var name = NewName();
        await client.RegisterAndLoginAsync(name);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/auth/me")).StatusCode);

        await factory.WithDbAsync(db => db.Users.Where(u => u.UserName == name)
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.IsDisabled, true)));

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);
    }

    [Fact]
    public async Task Changing_the_security_stamp_ends_the_current_session()
    {
        var client = factory.NewClient();
        var name = NewName();
        await client.RegisterAndLoginAsync(name);

        await factory.WithDbAsync(db => db.Users.Where(u => u.UserName == name)
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.SecurityStamp, "changed")));

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);
    }

    [Fact]
    public async Task Logout_ends_the_session()
    {
        var client = factory.NewClient();
        await client.RegisterAndLoginAsync(NewName());

        var logout = await client.PostAsync("/api/auth/logout");

        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);
    }

    [Fact]
    public async Task Anonymous_requests_get_401_without_a_redirect()
    {
        var client = factory.NewClient();
        await client.RefreshTokenAsync();

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsync("/api/auth/logout")).StatusCode);
    }

    [Theory]
    [InlineData("/api/auth/register")]
    [InlineData("/api/auth/login")]
    public async Task Anonymous_posts_without_an_antiforgery_token_are_rejected(string url)
    {
        var client = factory.NewClient();
        var name = NewName();
        await client.RegisterAsync(name);
        object body = url.EndsWith("login")
            ? new { identifier = name, password = ApiClient.Password }
            : ApiClient.Registration(NewName());

        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsync(url, body, sendToken: false)).StatusCode);
        // The same request with the token succeeds, so the token was the only problem.
        Assert.True((await client.PostAsync(url, body)).IsSuccessStatusCode);
    }

    [Fact]
    public async Task Logout_rejects_missing_and_pre_login_tokens()
    {
        var client = factory.NewClient();
        var name = NewName();
        await client.RegisterAsync(name);
        await client.LoginAsync(name); // the token held now was issued to the anonymous visitor

        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsync("/api/auth/logout", sendToken: false)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsync("/api/auth/logout")).StatusCode);

        await client.RefreshTokenAsync();
        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsync("/api/auth/logout")).StatusCode);
    }

    private static async Task<string?> TitleOf(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("title").GetString();
}

public class RateLimitTests(RateLimitedApiFactory factory) : IClassFixture<RateLimitedApiFactory>
{
    [Fact]
    public async Task Repeated_login_attempts_are_throttled()
    {
        var client = factory.NewClient();
        for (var i = 0; i < 3; i++)
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.LoginAsync("nobody")).StatusCode);

        Assert.Equal(HttpStatusCode.TooManyRequests, (await client.LoginAsync("nobody")).StatusCode);
    }
}
