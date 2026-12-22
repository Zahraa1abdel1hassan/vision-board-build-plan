using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using VisionBoard.Api.DTOs;
using VisionBoard.Api.Services;

namespace VisionBoard.Api.Controllers;

[Route("api/templates")]
public class TemplatesController(ITemplateService templates, IBoardService boards) : ApiControllerBase
{
    private const string LanguagePattern = "^(ar|en)$";

    [HttpGet]
    public Task<List<TemplateSummary>> List([FromQuery] TemplateQuery query, CancellationToken ct) =>
        templates.ListAsync(query, ct);

    [HttpGet("categories")]
    public Task<List<TemplateCategoryResponse>> Categories(
        CancellationToken ct, [RegularExpression(LanguagePattern)] string language = "ar") =>
        templates.ListCategoriesAsync(language, ct);

    /// <summary>The complete template. Changes nothing; edit the returned content and send it to apply.</summary>
    [HttpGet("{id:guid}")]
    public Task<TemplatePreview> Preview(
        Guid id, CancellationToken ct, [RegularExpression(LanguagePattern)] string language = "ar") =>
        templates.PreviewAsync(id, language, ct);

    /// <summary>Copies the template, or the customized content, into a board the user owns.</summary>
    [HttpPost("{id:guid}/apply")]
    [ProducesResponseType<BoardResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Apply(Guid id, ApplyTemplateRequest request, CancellationToken ct)
    {
        var boardId = await templates.ApplyAsync(UserId, id, request, ct);
        var board = await boards.GetAsync(UserId, boardId, includeArchived: false, ct);
        return CreatedAtAction(nameof(BoardsController.Get), "Boards", new { id = boardId }, board);
    }
}
