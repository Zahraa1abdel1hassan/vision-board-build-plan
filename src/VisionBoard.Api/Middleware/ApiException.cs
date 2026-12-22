using Microsoft.AspNetCore.Diagnostics;

namespace VisionBoard.Api.Middleware;

/// <summary>A failure the client should be told about. Becomes a problem+json response.</summary>
public class ApiException(int statusCode, string code, string message) : Exception(message)
{
    public int StatusCode { get; } = statusCode;

    /// <summary>Stable identifier that clients translate.</summary>
    public string Code { get; } = code;

    /// <summary>Also used for other users' resources, so their existence is not revealed.</summary>
    public static ApiException NotFound() =>
        new(StatusCodes.Status404NotFound, "not_found", "Not found.");

    public static ApiException Invalid(string code, string message) =>
        new(StatusCodes.Status400BadRequest, code, message);

    public static ApiException Conflict(string code, string message) =>
        new(StatusCodes.Status409Conflict, code, message);
}

public class ApiExceptionHandler(IProblemDetailsService problems) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        if (exception is not ApiException error) return false;

        context.Response.StatusCode = error.StatusCode;
        return await problems.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails =
            {
                Status = error.StatusCode,
                Title = error.Message,
                Extensions = { ["code"] = error.Code },
            },
        });
    }
}
