using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;

namespace VisionBoard.Api.Controllers;

[ApiController]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
public abstract class ApiControllerBase : ControllerBase
{
    /// <summary>Always taken from the session, never from the request.</summary>
    protected Guid UserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
