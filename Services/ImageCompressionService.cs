using ImageMagick;
using System.IO.Compression;

namespace ImageCompressApi.Services;

public class ImageCompressionService
{
    private const int MaxDimension = 1920;
    private const uint JpegQuality = 75;
    private const uint WebpQuality = 80;

    // ─── Compress ─────────────────────────────────────────────────────────────

    public Stream CompressToStream(Stream input, string fileName)
    {
        using var image = new MagickImage(input);
        ResizeIfNeeded(image, MaxDimension);
        SetFormat(image, Path.GetExtension(fileName));
        var output = new MemoryStream();
        image.Write(output);
        output.Position = 0;
        return output;
    }

    public void CompressToFile(Stream input, string outputPath)
    {
        using var image = new MagickImage(input);
        ResizeIfNeeded(image, MaxDimension);
        SetFormat(image, Path.GetExtension(outputPath));
        image.Write(outputPath);
    }

    // ─── Format conversions ───────────────────────────────────────────────────

    public Stream ConvertToPng(Stream input)
        => Convert(input, MagickFormat.Png, null);

    public Stream ConvertToJpg(Stream input, uint quality = 80)
        => Convert(input, MagickFormat.Jpeg, quality);

    public Stream ConvertToWebP(Stream input)
        => Convert(input, MagickFormat.WebP, WebpQuality);

    public Stream ConvertToGif(Stream input)
        => Convert(input, MagickFormat.Gif, null);

    public Stream ConvertToAvif(Stream input)
        => Convert(input, MagickFormat.Avif, WebpQuality);

    // ─── Resize ───────────────────────────────────────────────────────────────

    public Stream Resize(Stream input, int width, int height, bool maintainAspect = true)
    {
        using var image = new MagickImage(input);
        var geo = new MagickGeometry((uint)width, (uint)height)
        {
            IgnoreAspectRatio = !maintainAspect
        };
        image.Resize(geo);
        var output = new MemoryStream();
        image.Write(output);
        output.Position = 0;
        return output;
    }

    // ─── Grayscale ────────────────────────────────────────────────────────────

    public Stream ConvertToGrayscale(Stream input, string fileName)
    {
        using var image = new MagickImage(input);
        image.Grayscale();
        SetFormat(image, Path.GetExtension(fileName));
        var output = new MemoryStream();
        image.Write(output);
        output.Position = 0;
        return output;
    }

    // ─── Flip / Flop / Rotate ─────────────────────────────────────────────────

    public Stream Flip(Stream input)
    {
        using var image = new MagickImage(input);
        image.Flip();
        var output = new MemoryStream();
        image.Write(output);
        output.Position = 0;
        return output;
    }

    public Stream Flop(Stream input)
    {
        using var image = new MagickImage(input);
        image.Flop();
        var output = new MemoryStream();
        image.Write(output);
        output.Position = 0;
        return output;
    }

    public Stream RotateImage(Stream input, double degrees)
    {
        using var image = new MagickImage(input);
        image.Rotate(degrees);
        var output = new MemoryStream();
        image.Write(output);
        output.Position = 0;
        return output;
    }

    // ─── Crop ─────────────────────────────────────────────────────────────────

    public Stream CropImage(Stream input, int x, int y, int width, int height)
    {
        using var image = new MagickImage(input);
        image.Crop(new MagickGeometry(x, y, (uint)width, (uint)height));
        var output = new MemoryStream();
        image.Write(output);
        output.Position = 0;
        return output;
    }

    // ─── Remove Background ───────────────────────────────────────────────────

    /// <summary>
    /// Removes a near-solid background colour by flood-filling from each corner
    /// with transparency.  Works great for product/logo images on white, black,
    /// or any uniform background.  Result is always PNG (supports alpha).
    /// </summary>
    public Stream RemoveBackground(Stream input, int fuzzPercent = 15)
    {
        using var image = new MagickImage(input);

        // Ensure the image has an alpha channel to support transparency
        image.Alpha(AlphaOption.Set);

        // Fuzz controls how similar colours are treated as the same background colour
        image.ColorFuzz = new Percentage(fuzzPercent);

        uint w = image.Width;
        uint h = image.Height;

        // Flood-fill transparency from each corner to erase the background
        image.FloodFill(MagickColors.Transparent, 0,           0);
        image.FloodFill(MagickColors.Transparent, (int)w - 1,  0);
        image.FloodFill(MagickColors.Transparent, 0,           (int)h - 1);
        image.FloodFill(MagickColors.Transparent, (int)w - 1,  (int)h - 1);

        image.Format = MagickFormat.Png;
        var output = new MemoryStream();
        image.Write(output);
        output.Position = 0;
        return output;
    }

    // ─── Add Text Watermark ───────────────────────────────────────────────────

    public Stream AddTextWatermark(Stream input, string text, string fileName, int fontSize = 36, int opacity = 40)
    {
        using var image = new MagickImage(input);

        var settings = new MagickReadSettings();
        using var watermark = new MagickImage(
            $"label:{text}",
            new MagickReadSettings
            {
                BackgroundColor = MagickColors.Transparent,
                FillColor = new MagickColor(128, 128, 128, (byte)(255 * opacity / 100)),
                FontPointsize = fontSize,
            });

        watermark.Rotate(-30);
        image.Composite(watermark,
            (int)(image.Width / 2 - watermark.Width / 2),
            (int)(image.Height / 2 - watermark.Height / 2),
            CompositeOperator.Over);

        SetFormat(image, Path.GetExtension(fileName));
        var output = new MemoryStream();
        image.Write(output);
        output.Position = 0;
        return output;
    }

    // ─── Bulk operations ──────────────────────────────────────────────────────

    public async Task BulkConvertToWebP(IEnumerable<IFormFile> images, string outputDir)
    {
        Directory.CreateDirectory(outputDir);
        foreach (var image in images)
        {
            await using var stream = image.OpenReadStream();
            var converted = ConvertToWebP(stream);
            var path = Path.Combine(outputDir, $"{Path.GetFileNameWithoutExtension(image.FileName)}.webp");
            await using var file = new FileStream(path, FileMode.Create, FileAccess.Write);
            await converted.CopyToAsync(file);
        }
    }

    // ─── PDF → Images (requires Ghostscript on host) ──────────────────────────

    public Stream PdfToImagesZip(Stream pdfInput, int density = 150)
    {
        var pdfBytes = ReadAllBytes(pdfInput);
        var settings = new MagickReadSettings
        {
            Density = new Density(density),
            Format = MagickFormat.Pdf
        };

        var zipBuf = new MemoryStream();
        using var archive = new ZipArchive(zipBuf, ZipArchiveMode.Create, leaveOpen: true);

        using var images = new MagickImageCollection();
        images.Read(pdfBytes, settings);

        int i = 1;
        foreach (IMagickImage<ushort> img in images)
        {
            img.Format = MagickFormat.Jpeg;
            img.Quality = 85;
            var imgBuf = new MemoryStream();
            img.Write(imgBuf);

            var entry = archive.CreateEntry($"page_{i:D3}.jpg", CompressionLevel.Optimal);
            using var entryStream = entry.Open();
            imgBuf.Position = 0;
            imgBuf.CopyTo(entryStream);
            i++;
        }

        archive.Dispose();
        zipBuf.Position = 0;
        return zipBuf;
    }

    // ─── Helpers ─────────────────────────────────────────────────────────────

    private static Stream Convert(Stream input, MagickFormat format, uint? quality)
    {
        using var image = new MagickImage(input);
        image.Format = format;
        if (quality.HasValue) image.Quality = quality.Value;
        var output = new MemoryStream();
        image.Write(output);
        output.Position = 0;
        return output;
    }

    private static void SetFormat(MagickImage image, string ext)
    {
        image.Format = ext.ToLowerInvariant() switch
        {
            ".png"  => MagickFormat.Png,
            ".gif"  => MagickFormat.Gif,
            ".webp" => MagickFormat.WebP,
            ".avif" => MagickFormat.Avif,
            _       => MagickFormat.Jpeg
        };
        if (image.Format is MagickFormat.Jpeg or MagickFormat.WebP)
            image.Quality = JpegQuality;
    }

    private static void ResizeIfNeeded(MagickImage image, int max)
    {
        if (image.Width > (uint)max || image.Height > (uint)max)
            image.Resize(new MagickGeometry((uint)max, (uint)max));
    }

    private static byte[] ReadAllBytes(Stream s)
    {
        using var ms = new MemoryStream();
        s.CopyTo(ms);
        return ms.ToArray();
    }
}
