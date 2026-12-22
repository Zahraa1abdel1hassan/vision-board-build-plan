using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VisionBoard.Api.Authorization;
using VisionBoard.Api.Data;
using VisionBoard.Api.Entities;
using VisionBoard.Api.Services;

namespace VisionBoard.Api.Configuration;

public static class ServiceCollectionExtensions
{
    public const string AuthRateLimitPolicy = "auth";

    public static IServiceCollection AddDatabase(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException("Connection string 'Default' is not configured.");
        // Applying migrations also adds any missing built-in templates. The dotnet-ef tool calls the
        // synchronous hook and MigrateAsync the asynchronous one, so both are needed.
        return services.AddDbContext<AppDbContext>(options => options
            .UseSqlServer(connectionString)
            .UseSeeding((db, _) => TemplateSeeder.AddMissing((AppDbContext)db))
            .UseAsyncSeeding((db, _, _) =>
            {
                TemplateSeeder.AddMissing((AppDbContext)db);
                return Task.CompletedTask;
            }));
    }

    public static IServiceCollection AddClock(
        this IServiceCollection services, IConfiguration configuration, IWebHostEnvironment environment)
    {
        var offsetDays = environment.IsDevelopment() ? configuration.GetValue<int>("Clock:OffsetDays") : 0;
        return services.AddSingleton(offsetDays == 0 ? TimeProvider.System : new ShiftedClock(offsetDays));
    }

    public static IServiceCollection AddBoards(this IServiceCollection services)
    {
        services.AddOptions<PhotoOptions>().BindConfiguration(PhotoOptions.Section)
            .ValidateDataAnnotations().ValidateOnStart();
        // Stops oversized bodies early. The slack leaves room for the multipart wrapping, so that
        // PhotoService can still answer slightly oversized photos with a clear message.
        services.AddOptions<FormOptions>().Configure<IOptions<PhotoOptions>>((form, photos) =>
            form.MultipartBodyLengthLimit = photos.Value.MaxUploadBytes + 1024 * 1024);

        services.AddSingleton<ImageProcessor>();
        services.AddSingleton<PhotoStorage>();
        services.AddScoped<IPhotoService, PhotoService>();
        services.AddScoped<IBoardService, BoardService>();
        services.AddScoped<IPlanService, PlanService>();
        services.AddScoped<ICompletionService, CompletionService>();
        services.AddScoped<IDailyNoteService, DailyNoteService>();
        services.AddScoped<ITemplateService, TemplateService>();
        services.AddScoped<ITemplateAuthoringService, TemplateAuthoringService>();
        return services;
    }

    public static IServiceCollection AddAuth(this IServiceCollection services, IWebHostEnvironment environment)
    {
        services.AddOptions<AuthOptions>().BindConfiguration(AuthOptions.Section)
            .ValidateDataAnnotations().ValidateOnStart();

        // The dev proxy reaches the API over plain HTTP; everywhere else cookies require HTTPS.
        var securePolicy = environment.IsDevelopment()
            ? CookieSecurePolicy.SameAsRequest
            : CookieSecurePolicy.Always;

        services.AddIdentityCore<ApplicationUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
                // Any character, because the username defaults to the email, which may contain an
                // apostrophe or Arabic letters. RegisterRequest restricts usernames people choose.
                options.User.AllowedUserNameCharacters = "";
                // Length over composition rules, following NIST SP 800-63B.
                options.Password.RequiredLength = 10;
                options.Password.RequiredUniqueChars = 4;
                options.Password.RequireDigit = false;
                options.Password.RequireLowercase = false;
                options.Password.RequireUppercase = false;
                options.Password.RequireNonAlphanumeric = false;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
            })
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<AppDbContext>()
            .AddSignInManager()
            .AddDefaultTokenProviders();

        services.AddAuthentication(IdentityConstants.ApplicationScheme).AddIdentityCookies();
        services.AddScoped<SessionCookieEvents>();
        services.AddOptions<CookieAuthenticationOptions>(IdentityConstants.ApplicationScheme)
            .Configure<IOptions<AuthOptions>>((cookie, auth) =>
            {
                cookie.Cookie.Name = "VisionBoard.Auth";
                cookie.Cookie.HttpOnly = true;
                cookie.Cookie.SameSite = SameSiteMode.Lax;
                cookie.Cookie.SecurePolicy = securePolicy;
                cookie.ExpireTimeSpan = TimeSpan.FromDays(auth.Value.SessionDays);
                cookie.SlidingExpiration = true;
                cookie.EventsType = typeof(SessionCookieEvents);
            });

        // Endpoints are private unless they opt out with [AllowAnonymous].
        services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

        services.AddAntiforgery(options =>
        {
            options.HeaderName = "X-XSRF-TOKEN";
            options.Cookie.Name = "VisionBoard.Antiforgery";
            options.Cookie.HttpOnly = true;
            options.Cookie.SameSite = SameSiteMode.Strict;
            options.Cookie.SecurePolicy = securePolicy;
        });

        // "WithViews" registers the antiforgery filter services; AddControllers() alone does not.
        services.AddControllersWithViews(options => options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy(AuthRateLimitPolicy, context => RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = context.RequestServices
                        .GetRequiredService<IOptions<AuthOptions>>().Value.AttemptsPerMinute,
                    Window = TimeSpan.FromMinutes(1),
                }));
        });

        services.AddScoped<IAuthService, AuthService>();
        return services;
    }
}
