using Microsoft.Extensions.Options;
using VisionBoard.Api.Configuration;

namespace VisionBoard.Api.Services;

/// <summary>Files on disk under random names chosen here. No client value ever reaches a path.</summary>
public class PhotoStorage
{
    private readonly string root;

    public PhotoStorage(IOptions<PhotoOptions> options, IWebHostEnvironment environment)
    {
        root = Path.GetFullPath(
            Environment.ExpandEnvironmentVariables(options.Value.StoragePath), environment.ContentRootPath);
        var webRoot = Path.GetFullPath(environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot"));
        if ((root + Path.DirectorySeparatorChar).StartsWith(
                webRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Photos:StoragePath must be outside wwwroot.");
        Directory.CreateDirectory(root);
    }

    public async Task<string> SaveAsync(byte[] bytes, CancellationToken ct)
    {
        var name = $"{Guid.NewGuid():N}.webp";
        try
        {
            await File.WriteAllBytesAsync(PathOf(name), bytes, ct);
        }
        catch
        {
            Delete(name);
            throw;
        }
        return name;
    }

    /// <summary>Returns null when the file is missing.</summary>
    public Stream? Open(string name) => File.Exists(PathOf(name)) ? File.OpenRead(PathOf(name)) : null;

    public void Delete(string name) => File.Delete(PathOf(name));

    private string PathOf(string name) => Path.GetFileName(name) == name
        ? Path.Combine(root, name)
        : throw new InvalidOperationException("Invalid storage name.");
}
