using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VisionBoard.Api.Data;
using VisionBoard.Api.DTOs;
using VisionBoard.Api.Entities;

namespace VisionBoard.Api.Services;

public class AuthService(
    UserManager<ApplicationUser> users,
    SignInManager<ApplicationUser> signIn,
    IPasswordHasher<ApplicationUser> hasher,
    AppDbContext db,
    TimeProvider clock,
    ILogger<AuthService> logger) : IAuthService
{
    private static readonly ApplicationUser DummyUser = new() { DisplayName = "" };
    private static string? dummyHash;

    public async Task<RegisterResult> RegisterAsync(RegisterRequest request, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        var user = new ApplicationUser
        {
            Email = request.Email.Trim(),
            UserName = string.IsNullOrEmpty(request.Username) ? request.Email.Trim() : request.Username,
            DisplayName = request.DisplayName.Trim(),
            PreferredLanguage = request.PreferredLanguage,
            TimeZone = TimeZoneResolver.Normalize(request.TimeZone),
            CreatedAtUtc = clock.GetUtcNow(),
        };

        IdentityResult result;
        try
        {
            result = await users.CreateAsync(user, request.Password);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            // Two registrations raced past Identity's checks; the unique index stopped the second.
            return new RegisterResult(RegisterStatus.Duplicate);
        }

        if (result.Succeeded)
        {
            logger.LogInformation("User {UserId} registered", user.Id);
            return new RegisterResult(RegisterStatus.Created, CurrentUserResponse.From(user));
        }

        var codes = result.Errors.Select(e => e.Code).ToList();
        var isDuplicate = codes.Any(c =>
            c is nameof(IdentityErrorDescriber.DuplicateEmail) or nameof(IdentityErrorDescriber.DuplicateUserName));
        return isDuplicate
            ? new RegisterResult(RegisterStatus.Duplicate)
            : new RegisterResult(RegisterStatus.Invalid, ErrorCodes: codes);
    }

    public async Task<CurrentUserResponse?> LoginAsync(LoginRequest request)
    {
        var identifier = request.Identifier.Trim();
        var user = identifier.Contains('@')
            ? await users.FindByEmailAsync(identifier)
            : await users.FindByNameAsync(identifier);

        if (user is null || await users.IsLockedOutAsync(user))
        {
            // Spend the same hashing time as a real check so timing does not reveal the account.
            dummyHash ??= hasher.HashPassword(DummyUser, Guid.NewGuid().ToString());
            hasher.VerifyHashedPassword(DummyUser, dummyHash, request.Password);
            return null;
        }

        var check = await signIn.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);
        if (!check.Succeeded || user.IsDisabled)
        {
            logger.LogInformation("Rejected login for user {UserId}", user.Id);
            return null;
        }

        user.LastActivityAtUtc = clock.GetUtcNow();
        await users.UpdateAsync(user);
        await signIn.SignInAsync(user, request.RememberMe);
        return CurrentUserResponse.From(user);
    }

    public Task LogoutAsync() => signIn.SignOutAsync();

    public async Task<CurrentUserResponse?> GetCurrentUserAsync(ClaimsPrincipal principal) =>
        await users.GetUserAsync(principal) is { } user ? CurrentUserResponse.From(user) : null;

    public Task SetLanguageAsync(Guid userId, string language, CancellationToken ct) =>
        db.Users.Where(u => u.Id == userId)
            .ExecuteUpdateAsync(set => set.SetProperty(u => u.PreferredLanguage, language), ct);
}
