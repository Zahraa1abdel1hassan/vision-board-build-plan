using System.ComponentModel.DataAnnotations;

namespace VisionBoard.Api.Configuration;

public class PhotoOptions
{
    public const string Section = "Photos";

    /// <summary>Private folder outside wwwroot. Environment variables such as %LOCALAPPDATA% are expanded.</summary>
    [Required]
    public string StoragePath { get; set; } = "";

    [Range(1, 25)]
    public int MaxUploadMegabytes { get; set; } = 5;

    /// <summary>Checked before decoding, so a small file cannot expand into a huge image.</summary>
    [Range(1, 200)]
    public int MaxMegapixels { get; set; } = 50;

    /// <summary>Longest side of the stored image.</summary>
    [Range(200, 8000)]
    public int MaxStoredDimension { get; set; } = 2000;

    [Range(1, 10_000)]
    public int MaxPhotosPerUser { get; set; } = 300;

    public long MaxUploadBytes => MaxUploadMegabytes * 1024L * 1024L;
}
