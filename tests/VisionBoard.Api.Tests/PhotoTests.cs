using System.Net;
using System.Text;
using SkiaSharp;

namespace VisionBoard.Api.Tests;

public static class TestImages
{
    /// <summary>Left half red, right half blue.</summary>
    public static byte[] Create(
        int width = 60, int height = 40, SKEncodedImageFormat format = SKEncodedImageFormat.Jpeg)
    {
        using var surface = SKSurface.Create(new SKImageInfo(width, height));
        surface.Canvas.Clear(SKColors.Blue);
        using var red = new SKPaint { Color = SKColors.Red };
        surface.Canvas.DrawRect(0, 0, width / 2f, height, red);
        using var image = surface.Snapshot();
        using var data = image.Encode(format, 95);
        return data.ToArray();
    }

    /// <summary>Adds an EXIF block with the given orientation and a recognizable description.</summary>
    public static byte[] WithExif(byte[] jpeg, byte orientation, string description)
    {
        var text = Encoding.ASCII.GetBytes(description + "\0");
        List<byte> tiff =
        [
            .. "MM\0*"u8, 0, 0, 0, 8, // big-endian header, first directory at offset 8
            0, 2, // two entries
            0x01, 0x0E, 0, 2, 0, 0, 0, (byte)text.Length, 0, 0, 0, 38, // ImageDescription, stored at offset 38
            0x01, 0x12, 0, 3, 0, 0, 0, 1, 0, orientation, 0, 0, // Orientation
            0, 0, 0, 0,
            .. text,
        ];
        List<byte> body = [.. "Exif\0\0"u8, .. tiff];
        var length = body.Count + 2;
        return [.. jpeg[..2], 0xFF, 0xE1, (byte)(length >> 8), (byte)length, .. body, .. jpeg[2..]];
    }
}

[Collection(ApiCollection.Name)]
public class PhotoTests(ApiFactory factory)
{
    private static async Task<SKBitmap> DownloadAsync(ApiClient client, Guid id) =>
        SKBitmap.Decode(await (await client.GetAsync($"/api/photos/{id}")).Content.ReadAsByteArrayAsync());

    private static async Task<Guid> UploadedAsync(ApiClient client, byte[] bytes) =>
        (await ApiClient.ReadAsync(await client.UploadAsync(bytes))).GetProperty("id").GetGuid();

    [Theory]
    [InlineData(SKEncodedImageFormat.Jpeg)]
    [InlineData(SKEncodedImageFormat.Png)]
    [InlineData(SKEncodedImageFormat.Webp)]
    public async Task Allowed_formats_are_stored_as_webp_and_served_privately(SKEncodedImageFormat format)
    {
        var client = await factory.NewUserAsync();

        var upload = await client.UploadAsync(TestImages.Create(format: format), "../../evil.aspx", "text/html");
        var photo = await ApiClient.ReadAsync(upload);
        var response = await client.GetAsync($"/api/photos/{photo.GetProperty("id").GetGuid()}");

        Assert.DoesNotContain("torage", photo.GetRawText()); // no storage name or path
        Assert.Equal("image/webp", response.Content.Headers.ContentType!.MediaType);
        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.True(response.Headers.CacheControl!.Private);
        Assert.All(Directory.GetFiles(factory.PhotoFolder), f => Assert.Matches("^[0-9a-f]{32}[.]webp$", Path.GetFileName(f)));
    }

    public static TheoryData<string, byte[]> Disguised => new()
    {
        { "svg", "<svg xmlns='http://www.w3.org/2000/svg'><script>alert(1)</script></svg>"u8.ToArray() },
        { "html", "<html></html>"u8.ToArray() },
        { "gif", [.. "GIF89a"u8, 1, 0, 1, 0, 0, 0, 0, 0x3B] },
        { "bmp", [.. "BM"u8, .. new byte[60]] },
        { "signature only", [0xFF, 0xD8, 0xFF, 0xE0, 1, 2, 3, 4] },
        { "empty", [] },
    };

    [Theory, MemberData(nameof(Disguised))]
    public async Task Other_files_named_jpg_are_rejected(string kind, byte[] bytes)
    {
        var client = await factory.NewUserAsync();
        var status = (await client.UploadAsync(bytes)).StatusCode;
        Assert.True(status is HttpStatusCode.UnsupportedMediaType or HttpStatusCode.BadRequest, $"{kind}: {status}");
        Assert.Empty((await client.GetJsonAsync("/api/photos")).EnumerateArray());
    }

    [Fact]
    public async Task Truncated_photo_is_rejected()
    {
        var client = await factory.NewUserAsync();
        var png = TestImages.Create(400, 400, SKEncodedImageFormat.Png);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.UploadAsync(png[..(png.Length / 2)])).StatusCode);
    }

    [Fact]
    public async Task Files_over_5_megabytes_are_rejected()
    {
        var client = await factory.NewUserAsync();
        var limit = 5 * 1024 * 1024;
        byte[] Padded(int size) => [.. TestImages.Create(), .. new byte[size - TestImages.Create().Length]];

        Assert.Equal(HttpStatusCode.Created, (await client.UploadAsync(Padded(limit))).StatusCode);
        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, (await client.UploadAsync(Padded(limit + 1))).StatusCode);
        Assert.False((await client.UploadAsync(Padded(limit * 2))).IsSuccessStatusCode);
    }

    [Fact]
    public async Task Image_with_too_many_pixels_is_rejected_before_decoding()
    {
        var client = await factory.NewUserAsync();
        // Claims 60000 x 60000 pixels in a file of a few dozen bytes.
        var png = TestImages.Create(1, 1, SKEncodedImageFormat.Png);
        foreach (var offset in new[] { 16, 20 }) new byte[] { 0, 0, 0xEA, 0x60 }.CopyTo(png, offset);
        BitConverter.GetBytes(System.Net.IPAddress.HostToNetworkOrder((int)Crc32(png.AsSpan(12, 17)))).CopyTo(png, 29);

        var response = await client.UploadAsync(png);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("photo_dimensions", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Large_photos_are_scaled_down()
    {
        var client = await factory.NewUserAsync();
        using var stored = await DownloadAsync(client, await UploadedAsync(client, TestImages.Create(3000, 1500)));
        Assert.Equal((2000, 1000), (stored.Width, stored.Height));
    }

    [Theory] // Where the red (left) half must end up for each EXIF orientation of a 60 x 40 photo.
    [InlineData(1, 60, 40, "left")]
    [InlineData(2, 60, 40, "right")]
    [InlineData(3, 60, 40, "right")]
    [InlineData(4, 60, 40, "left")]
    [InlineData(5, 40, 60, "top")]
    [InlineData(6, 40, 60, "top")]
    [InlineData(7, 40, 60, "bottom")]
    [InlineData(8, 40, 60, "bottom")]
    public async Task Rotation_is_applied_and_metadata_removed(byte orientation, int width, int height, string red)
    {
        var client = await factory.NewUserAsync();
        var upload = TestImages.WithExif(TestImages.Create(), orientation, "SECRET-GPS-LOCATION");

        var id = await UploadedAsync(client, upload);

        var bytes = await (await client.GetAsync($"/api/photos/{id}")).Content.ReadAsByteArrayAsync();
        Assert.DoesNotContain("SECRET", Encoding.ASCII.GetString(bytes));
        using var stored = SKBitmap.Decode(bytes);
        Assert.Equal((width, height), (stored.Width, stored.Height));
        var (x, y) = red switch
        {
            "left" => (5, height / 2), "right" => (width - 6, height / 2), "top" => (width / 2, 5), _ => (width / 2, height - 6),
        };
        Assert.True(stored.GetPixel(x, y).Red > 200, $"Expected red at the {red}.");
        Assert.True(stored.GetPixel(width - 1 - x, height - 1 - y).Blue > 200, $"Expected blue opposite the {red}.");
    }

    [Fact]
    public async Task Deleting_a_photo_removes_the_file_and_clears_goals()
    {
        var client = await factory.NewUserAsync();
        var before = Directory.GetFiles(factory.PhotoFolder);
        var photo = await UploadedAsync(client, TestImages.Create());
        var file = Directory.GetFiles(factory.PhotoFolder).Except(before).Single();
        var ids = await SampleBoard.CreateAsync(client);
        (await client.PutAsync($"/api/goals/{ids.Goal}", SampleBoard.GoalBody(photoId: photo))).EnsureSuccessStatusCode();

        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"/api/photos/{photo}")).StatusCode);

        Assert.False(File.Exists(file));
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/photos/{photo}")).StatusCode);
        var goal = (await client.GetJsonAsync($"/api/boards/{ids.Board}")).GetProperty("goals")[0];
        Assert.Equal(System.Text.Json.JsonValueKind.Null, goal.GetProperty("photoId").ValueKind);
    }

    private static uint Crc32(ReadOnlySpan<byte> bytes)
    {
        var crc = 0xFFFFFFFFu;
        foreach (var b in bytes)
        {
            crc ^= b;
            for (var i = 0; i < 8; i++) crc = (crc >> 1) ^ (0xEDB88320u & (uint)-(int)(crc & 1));
        }
        return ~crc;
    }
}
