using Microsoft.AspNetCore.Mvc;
using VisionBoard.Api.DTOs;
using VisionBoard.Api.Services;

namespace VisionBoard.Api.Controllers;

[Route("api/stages")]
public class StagesController(IPlanService plan) : ApiControllerBase
{
    [HttpPut("{id:guid}")]
    public Task<StageResponse> Update(Guid id, SaveStageRequest request, CancellationToken ct) =>
        plan.UpdateStageAsync(UserId, id, request, ct);

    /// <summary>Archives the stage, which keeps its completion history.</summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await plan.SetStageArchivedAsync(UserId, id, archived: true, ct);
        return NoContent();
    }

    [HttpPost("{id:guid}/restore")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Restore(Guid id, CancellationToken ct)
    {
        await plan.SetStageArchivedAsync(UserId, id, archived: false, ct);
        return NoContent();
    }

    [HttpPost("{id:guid}/tasks")]
    [ProducesResponseType<TaskResponse>(StatusCodes.Status201Created)]
    public async Task<IActionResult> AddTask(Guid id, SaveTaskRequest request, CancellationToken ct) =>
        StatusCode(StatusCodes.Status201Created, await plan.CreateTaskAsync(UserId, id, request, ct));

    [HttpPut("{id:guid}/tasks/order")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ReorderTasks(Guid id, ReorderRequest request, CancellationToken ct)
    {
        await plan.ReorderTasksAsync(UserId, id, request.Ids, ct);
        return NoContent();
    }
}
