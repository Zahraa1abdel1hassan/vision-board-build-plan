using Microsoft.AspNetCore.Mvc;
using VisionBoard.Api.DTOs;
using VisionBoard.Api.Services;

namespace VisionBoard.Api.Controllers;

[Route("api/boards")]
public class BoardsController(IBoardService boards, IPlanService plan, ICompletionService completions,
    IDailyNoteService notes) : ApiControllerBase
{
    [HttpGet]
    public Task<List<BoardSummary>> List(CancellationToken ct) => boards.ListAsync(UserId, ct);

    [HttpGet("{id:guid}")]
    public Task<BoardResponse> Get(Guid id, CancellationToken ct, bool includeArchived = false) =>
        boards.GetAsync(UserId, id, includeArchived, ct);

    [HttpPost]
    [ProducesResponseType<BoardResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(SaveBoardRequest request, CancellationToken ct)
    {
        var board = await boards.CreateAsync(UserId, request, ct);
        return CreatedAtAction(nameof(Get), new { id = board.Id }, board);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public Task<BoardResponse> Update(Guid id, SaveBoardRequest request, CancellationToken ct) =>
        boards.UpdateAsync(UserId, id, request, ct);

    /// <summary>Deactivates the board. Nothing is erased; an update with isActive restores it.</summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await boards.DeactivateAsync(UserId, id, ct);
        return NoContent();
    }

    [HttpPost("{id:guid}/goals")]
    [ProducesResponseType<GoalResponse>(StatusCodes.Status201Created)]
    public async Task<IActionResult> AddGoal(Guid id, SaveGoalRequest request, CancellationToken ct) =>
        StatusCode(StatusCodes.Status201Created, await plan.CreateGoalAsync(UserId, id, request, ct));

    [HttpPut("{id:guid}/goals/order")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ReorderGoals(Guid id, ReorderRequest request, CancellationToken ct)
    {
        await plan.ReorderGoalsAsync(UserId, id, request.Ids, ct);
        return NoContent();
    }

    /// <summary>Tasks to do and tasks done on the user's current date.</summary>
    [HttpGet("{id:guid}/today")]
    public Task<TodayResponse> Today(Guid id, CancellationToken ct) => completions.TodayAsync(UserId, id, ct);

    [HttpGet("{id:guid}/notes")]
    public Task<List<DailyNoteResponse>> Notes(Guid id, CancellationToken ct) => notes.ListAsync(UserId, id, ct);

    [HttpPut("{id:guid}/notes/{date}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> SaveNote(
        Guid id, DateOnly date, SaveDailyNoteRequest request, CancellationToken ct)
    {
        await notes.SaveAsync(UserId, id, date, request.Text, ct);
        return NoContent();
    }

    [HttpGet("{id:guid}/completions")]
    public Task<List<CompletionResponse>> Completions(
        Guid id, DateOnly? from, DateOnly? to, CancellationToken ct) =>
        completions.ListAsync(UserId, id, from, to, ct);
}
