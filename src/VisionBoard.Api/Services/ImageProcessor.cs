using Microsoft.Extensions.Options;
using SkiaSharp;
using VisionBoard.Api.Configuration;
using VisionBoard.Api.Middleware;

namespace VisionBoard.Api.Services;

public record ProcessedImage(byte[] Bytes, int Width, int Height)
{
    public const string MimeType = "image/webp";
}

/// <summary>
/// Turns an untrusted upload into a fresh WebP image. Only decoded pixels are kept, so metadata and
/// anything hidden in the original file are lost.
/// </summary>
public class ImageProcessor(IOptions<PhotoOptions> options)
{
    private const int WebpQuality = 85;

    // Decoding is memory-hungry; this bounds how much simultaneous uploads can use.
    private readonly SemaphoreSlim gate = new(2);

    public async Task<ProcessedImage> ProcessAsync(byte[] upload, CancellationToken ct)
    {
        if (!HasAllowedSignature(upload)) throw Unsupported();
        await gate.WaitAsync(ct);
        try
        {
            return await Task.Run(() => Process(upload), ct);
        }
        finally
        {
            gate.Release();
        }
    }

    public static bool HasAllowedSignature(ReadOnlySpan<byte> file) =>
        file.StartsWith((ReadOnlySpan<byte>)[0xFF, 0xD8, 0xFF])
        || file.StartsWith((ReadOnlySpan<byte>)[0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A])
        || (file.Length >= 12 && file.StartsWith("RIFF"u8) && file[8..12].SequenceEqual("WEBP"u8));

    private ProcessedImage Process(byte[] upload)
    {
        using var data = SKData.CreateCopy(upload);
        using var codec = SKCodec.Create(data);
        // Skia opens more formats than we accept, so check its answer as well as the signature.
        if (codec is null || codec.EncodedFormat
                is not (SKEncodedImageFormat.Jpeg or SKEncodedImageFormat.Png or SKEncodedImageFormat.Webp))
            throw Unsupported();

        var size = codec.Info.Size;
        if ((long)size.Width * size.Height > options.Value.MaxMegapixels * 1_000_000L)
            throw ApiException.Invalid("photo_dimensions", "The photo has too many pixels.");

        var info = new SKImageInfo(size.Width, size.Height, SKColorType.Rgba8888, SKAlphaType.Premul,
            SKColorSpace.CreateSrgb());
        using var decoded = new SKBitmap(info);
        if (codec.GetPixels(info, decoded.GetPixels()) != SKCodecResult.Success)
            throw ApiException.Invalid("photo_damaged", "The photo is damaged or incomplete.");

        using var upright = DrawUpright(decoded, codec.EncodedOrigin);
        using var encoded = upright.Encode(SKEncodedImageFormat.Webp, WebpQuality)
            ?? throw new InvalidOperationException("WebP encoding failed.");
        return new ProcessedImage(encoded.ToArray(), upright.Width, upright.Height);
    }

    /// <summary>Applies the camera's rotation, which re-encoding would otherwise discard, and limits the size.</summary>
    private SKImage DrawUpright(SKBitmap source, SKEncodedOrigin origin)
    {
        float w = source.Width, h = source.Height;
        // Rows map (x, y) in the stored pixels to upright coordinates.
        var orientation = origin switch
        {
            SKEncodedOrigin.TopRight => new SKMatrix(-1, 0, w, 0, 1, 0, 0, 0, 1),
            SKEncodedOrigin.BottomRight => new SKMatrix(-1, 0, w, 0, -1, h, 0, 0, 1),
            SKEncodedOrigin.BottomLeft => new SKMatrix(1, 0, 0, 0, -1, h, 0, 0, 1),
            SKEncodedOrigin.LeftTop => new SKMatrix(0, 1, 0, 1, 0, 0, 0, 0, 1),
            SKEncodedOrigin.RightTop => new SKMatrix(0, -1, h, 1, 0, 0, 0, 0, 1),
            SKEncodedOrigin.RightBottom => new SKMatrix(0, -1, h, -1, 0, w, 0, 0, 1),
            SKEncodedOrigin.LeftBottom => new SKMatrix(0, 1, 0, -1, 0, w, 0, 0, 1),
            _ => SKMatrix.Identity,
        };
        var turned = origin is SKEncodedOrigin.LeftTop or SKEncodedOrigin.RightTop
            or SKEncodedOrigin.RightBottom or SKEncodedOrigin.LeftBottom;
        var (uprightWidth, uprightHeight) = turned ? (h, w) : (w, h);
        var scale = Math.Min(1f, options.Value.MaxStoredDimension / Math.Max(w, h));

        var target = new SKImageInfo(
            Math.Max(1, (int)MathF.Round(uprightWidth * scale)),
            Math.Max(1, (int)MathF.Round(uprightHeight * scale)),
            SKColorType.Rgba8888, SKAlphaType.Premul, SKColorSpace.CreateSrgb());
        using var surface = SKSurface.Create(target)
            ?? throw new InvalidOperationException("Could not allocate the image surface.");
        using var image = SKImage.FromBitmap(source);
        surface.Canvas.Clear(SKColors.Transparent);
        surface.Canvas.SetMatrix(SKMatrix.CreateScale(scale, scale).PreConcat(orientation));
        surface.Canvas.DrawImage(image, 0, 0, new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));
        return surface.Snapshot();
    }

    private static ApiException Unsupported() =>
        new(StatusCodes.Status415UnsupportedMediaType, "photo_type", "Use a JPEG, PNG or WebP photo.");
}
