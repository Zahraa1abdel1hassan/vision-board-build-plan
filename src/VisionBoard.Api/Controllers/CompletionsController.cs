using Microsoft.AspNetCore.Mvc;
using VisionBoard.Api.DTOs;
using VisionBoard.Api.Services;

namespace VisionBoard.Api.Controllers;

[Route("api/completions")]
public class CompletionsController(ICompletionService completions) : ApiControllerBase
{
    [HttpPut("{id:guid}")]
    public Task<CompletionResponse> Update(Guid id, SaveCompletionRequest request, CancellationToken ct) =>
        completions.UpdateAsync(UserId, id, request, ct);

    /// <summary>Undoes a completion.</summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await completions.DeleteAsync(UserId, id, ct);
        return NoContent();
    }
}
