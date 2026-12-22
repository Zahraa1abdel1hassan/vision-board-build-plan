using Microsoft.AspNetCore.Mvc;
using VisionBoard.Api.DTOs;
using VisionBoard.Api.Services;

namespace VisionBoard.Api.Controllers;

[Route("api/tasks")]
public class TasksController(IPlanService plan, ICompletionService completions) : ApiControllerBase
{
    [HttpPut("{id:guid}")]
    public Task<TaskResponse> Update(Guid id, SaveTaskRequest request, CancellationToken ct) =>
        plan.UpdateTaskAsync(UserId, id, request, ct);

    /// <summary>Archives the task, which keeps its completion history.</summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await plan.SetTaskArchivedAsync(UserId, id, archived: true, ct);
        return NoContent();
    }

    [HttpPost("{id:guid}/restore")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Restore(Guid id, CancellationToken ct)
    {
        await plan.SetTaskArchivedAsync(UserId, id, archived: false, ct);
        return NoContent();
    }

    [HttpPost("{id:guid}/completions")]
    [ProducesResponseType<CompletionResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Complete(Guid id, CompleteTaskRequest request, CancellationToken ct) =>
        StatusCode(StatusCodes.Status201Created, await completions.CreateAsync(UserId, id, request, ct));
}
