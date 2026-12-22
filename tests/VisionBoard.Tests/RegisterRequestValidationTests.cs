using System.ComponentModel.DataAnnotations;
using VisionBoard.Api.DTOs;

namespace VisionBoard.Tests;

public class RegisterRequestValidationTests
{
    private static List<string> InvalidMembers(
        string email = "a@example.com", string? username = "valid.name", string displayName = "زهرة",
        string password = "long-enough-1", string language = "ar")
    {
        var request = new RegisterRequest
        {
            Email = email, Username = username, DisplayName = displayName,
            Password = password, PreferredLanguage = language,
        };
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(request, new ValidationContext(request), results, validateAllProperties: true);
        return results.SelectMany(r => r.MemberNames).ToList();
    }

    [Fact]
    public void Valid_request_passes() => Assert.Empty(InvalidMembers());

    [Theory]
    [InlineData("")]
    [InlineData("not-an-email")]
    public void Bad_email_fails(string email) => Assert.Contains("Email", InvalidMembers(email: email));

    [Theory]
    [InlineData("ab")]
    [InlineData("has space")]
    [InlineData("looks@like.email")]
    public void Bad_username_fails(string username) =>
        Assert.Contains("Username", InvalidMembers(username: username));

    [Fact]
    public void Username_may_be_omitted() => Assert.Empty(InvalidMembers(username: null));

    [Fact]
    public void Blank_display_name_fails() => Assert.Contains("DisplayName", InvalidMembers(displayName: "   "));

    [Fact]
    public void Short_password_fails() => Assert.Contains("Password", InvalidMembers(password: "short"));

    [Fact]
    public void Unsupported_language_fails() =>
        Assert.Contains("PreferredLanguage", InvalidMembers(language: "fr"));
}
