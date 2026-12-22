using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VisionBoard.Api.Configuration;
using VisionBoard.Api.Data;
using VisionBoard.Api.DTOs;
using VisionBoard.Api.Entities;
using VisionBoard.Api.Middleware;

namespace VisionBoard.Api.Services;

public interface IPhotoService
{
    Task<List<PhotoResponse>> ListAsync(Guid userId, CancellationToken ct);
    Task<PhotoResponse> UploadAsync(Guid userId, IFormFile file, CancellationToken ct);
    Task<(Stream Content, string MimeType)> OpenAsync(Guid userId, Guid photoId, CancellationToken ct);
    Task DeleteAsync(Guid userId, Guid photoId, CancellationToken ct);

    /// <summary>Rejects references to photos the user does not own.</summary>
    Task EnsureOwnedAsync(Guid userId, IEnumerable<Guid?> photoIds, CancellationToken ct);
}

public class PhotoService(
    AppDbContext db,
    PhotoStorage storage,
    ImageProcessor processor,
    IOptions<PhotoOptions> options,
    TimeProvider clock,
    ILogger<PhotoService> logger) : IPhotoService
{
    public Task<List<PhotoResponse>> ListAsync(Guid userId, CancellationToken ct) =>
        db.Photos.Where(p => p.OwnerId == userId).OrderByDescending(p => p.CreatedAtUtc)
            .Select(p => new PhotoResponse(p.Id, p.MimeType, p.SizeBytes, p.Width, p.Height, p.CreatedAtUtc))
            .ToListAsync(ct);

    public async Task<PhotoResponse> UploadAsync(Guid userId, IFormFile file, CancellationToken ct)
    {
        if (file.Length > options.Value.MaxUploadBytes)
            throw new ApiException(StatusCodes.Status413PayloadTooLarge, "photo_size",
                $"The photo is larger than {options.Value.MaxUploadMegabytes} MB.");
        if (await db.Photos.CountAsync(p => p.OwnerId == userId, ct) >= options.Value.MaxPhotosPerUser)
            throw ApiException.Conflict("photo_limit", "You have reached the photo limit.");

        using var buffer = new MemoryStream((int)file.Length);
        await file.CopyToAsync(buffer, ct);
        var image = await processor.ProcessAsync(buffer.ToArray(), ct);

        var photo = new Photo
        {
            OwnerId = userId,
            StorageName = await storage.SaveAsync(image.Bytes, ct),
            MimeType = ProcessedImage.MimeType,
            SizeBytes = image.Bytes.Length,
            Width = image.Width,
            Height = image.Height,
            CreatedAtUtc = clock.GetUtcNow(),
        };
        try
        {
            db.Photos.Add(photo);
            await db.SaveChangesAsync(ct);
        }
        catch
        {
            storage.Delete(photo.StorageName);
            throw;
        }
        return new PhotoResponse(
            photo.Id, photo.MimeType, photo.SizeBytes, photo.Width, photo.Height, photo.CreatedAtUtc);
    }

    public async Task<(Stream Content, string MimeType)> OpenAsync(Guid userId, Guid photoId, CancellationToken ct)
    {
        var photo = await FindAsync(userId, photoId, ct);
        return (storage.Open(photo.StorageName) ?? throw ApiException.NotFound(), photo.MimeType);
    }

    public async Task DeleteAsync(Guid userId, Guid photoId, CancellationToken ct)
    {
        var photo = await FindAsync(userId, photoId, ct);
        await foreach (var goal in db.Goals.Where(g => g.PhotoId == photoId).AsAsyncEnumerable().WithCancellation(ct))
            goal.PhotoId = null;
        db.Photos.Remove(photo);
        await db.SaveChangesAsync(ct);

        try
        {
            storage.Delete(photo.StorageName);
        }
        catch (IOException ex)
        {
            // The photo is already unreachable; only an orphaned file remains.
            logger.LogWarning(ex, "Could not delete the file of photo {PhotoId}", photoId);
        }
    }

    public async Task EnsureOwnedAsync(Guid userId, IEnumerable<Guid?> photoIds, CancellationToken ct)
    {
        var ids = photoIds.OfType<Guid>().Distinct().ToList();
        if (ids.Count > 0
            && await db.Photos.CountAsync(p => p.OwnerId == userId && ids.Contains(p.Id), ct) != ids.Count)
            throw ApiException.Invalid("photo_not_found", "The photo does not exist.");
    }

    private async Task<Photo> FindAsync(Guid userId, Guid photoId, CancellationToken ct) =>
        await db.Photos.SingleOrDefaultAsync(p => p.Id == photoId && p.OwnerId == userId, ct)
        ?? throw ApiException.NotFound();
}
