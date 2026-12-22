using Microsoft.AspNetCore.Mvc;
using VisionBoard.Api.DTOs;
using VisionBoard.Api.Services;

namespace VisionBoard.Api.Controllers;

[Route("api/goals")]
public class GoalsController(IPlanService plan) : ApiControllerBase
{
    [HttpPut("{id:guid}")]
    public Task<GoalResponse> Update(Guid id, SaveGoalRequest request, CancellationToken ct) =>
        plan.UpdateGoalAsync(UserId, id, request, ct);

    /// <summary>Archives the goal, which keeps its completion history.</summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await plan.SetGoalArchivedAsync(UserId, id, archived: true, ct);
        return NoContent();
    }

    [HttpPost("{id:guid}/restore")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Restore(Guid id, CancellationToken ct)
    {
        await plan.SetGoalArchivedAsync(UserId, id, archived: false, ct);
        return NoContent();
    }

    [HttpPost("{id:guid}/stages")]
    [ProducesResponseType<StageResponse>(StatusCodes.Status201Created)]
    public async Task<IActionResult> AddStage(Guid id, SaveStageRequest request, CancellationToken ct) =>
        StatusCode(StatusCodes.Status201Created, await plan.CreateStageAsync(UserId, id, request, ct));

    [HttpPut("{id:guid}/stages/order")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ReorderStages(Guid id, ReorderRequest request, CancellationToken ct)
    {
        await plan.ReorderStagesAsync(UserId, id, request.Ids, ct);
        return NoContent();
    }
}
