using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;
using VisionBoard.Api.DTOs;
using VisionBoard.Api.Services;

namespace VisionBoard.Api.Controllers;

[Route("api/photos")]
public class PhotosController(IPhotoService photos) : ApiControllerBase
{
    [HttpGet]
    public Task<List<PhotoResponse>> List(CancellationToken ct) => photos.ListAsync(UserId, ct);

    [HttpPost]
    [ProducesResponseType<PhotoResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status413PayloadTooLarge)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status415UnsupportedMediaType)]
    public async Task<IActionResult> Upload(IFormFile file, CancellationToken ct)
    {
        var photo = await photos.UploadAsync(UserId, file, ct);
        return CreatedAtAction(nameof(Get), new { id = photo.Id }, photo);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct)
    {
        var (content, mimeType) = await photos.OpenAsync(UserId, id, ct);
        // Browsers may keep a copy but must ask first, so ownership is checked on every view.
        Response.Headers.CacheControl = "private, no-cache";
        Response.Headers.XContentTypeOptions = "nosniff";
        return File(content, mimeType, lastModified: null, entityTag: new EntityTagHeaderValue($"\"{id:N}\""));
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await photos.DeleteAsync(UserId, id, ct);
        return NoContent();
    }
}
