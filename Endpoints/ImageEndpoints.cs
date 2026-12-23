using ImageCompressApi.Services;
using ImageMagick;
using Microsoft.AspNetCore.Mvc;

namespace ImageCompressApi.Endpoints;

public static class ImageEndpoints
{
    public static void MapImageEndpoints(this WebApplication app)
    {
        var g = app.MapGroup("/image").WithTags("Image Tools");

        g.MapPost("/compress",          Compress)         .DisableAntiforgery().WithSummary("Compress image");
        g.MapPost("/compress-save",     CompressSave)     .DisableAntiforgery().WithSummary("Compress image and save to server");
        g.MapPost("/to-webp",           ToWebP)           .DisableAntiforgery().WithSummary("Convert to WebP");
        g.MapPost("/to-png",            ToPng)            .DisableAntiforgery().WithSummary("Convert to PNG");
        g.MapPost("/to-jpg",            ToJpg)            .DisableAntiforgery().WithSummary("Convert to JPG");
        g.MapPost("/to-gif",            ToGif)            .DisableAntiforgery().WithSummary("Convert to GIF");
        g.MapPost("/resize",            Resize)           .DisableAntiforgery().WithSummary("Resize image");
        g.MapPost("/grayscale",         Grayscale)        .DisableAntiforgery().WithSummary("Convert to grayscale");
        g.MapPost("/flip",              Flip)             .DisableAntiforgery().WithSummary("Flip image vertically");
        g.MapPost("/flop",              Flop)             .DisableAntiforgery().WithSummary("Mirror image horizontally");
        g.MapPost("/rotate",            RotateImg)        .DisableAntiforgery().WithSummary("Rotate image");
        g.MapPost("/crop",              CropImg)          .DisableAntiforgery().WithSummary("Crop image to rectangle");
        g.MapPost("/remove-background", RemoveBackground) .DisableAntiforgery().WithSummary("Remove solid/uniform background colour");
        g.MapPost("/watermark",         WatermarkImg)     .DisableAntiforgery().WithSummary("Add text watermark to image");
        g.MapPost("/bulk-to-webp",      BulkToWebP)       .DisableAntiforgery().WithSummary("Bulk convert images to WebP");
    }

    // ── Handlers ──────────────────────────────────────────────────────────────

    private static IResult Compress(IFormFile file, ImageCompressionService svc, ILogger<Program> log)
    {
        try
        {
            var result = svc.CompressToStream(file.OpenReadStream(), file.FileName);
            return Results.File(result, Mime(file.FileName), $"compressed_{file.FileName}");
        }
        catch (Exception ex) { log.LogError(ex, nameof(Compress)); return Err(ex); }
    }

    private static IResult CompressSave(IFormFile file, ImageCompressionService svc, ILogger<Program> log)
    {
        try
        {
            var dir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images");
            Directory.CreateDirectory(dir);
            svc.CompressToFile(file.OpenReadStream(), Path.Combine(dir, file.FileName));
            return Results.Ok(new { message = "Saved successfully." });
        }
        catch (Exception ex) { log.LogError(ex, nameof(CompressSave)); return Err(ex); }
    }

    private static IResult ToWebP(IFormFile file, ImageCompressionService svc, ILogger<Program> log)
    {
        try { return Results.File(svc.ConvertToWebP(file.OpenReadStream()), "image/webp", ChangeExt(file.FileName, ".webp")); }
        catch (Exception ex) { log.LogError(ex, nameof(ToWebP)); return Err(ex); }
    }

    private static IResult ToPng(IFormFile file, ImageCompressionService svc, ILogger<Program> log)
    {
        try { return Results.File(svc.ConvertToPng(file.OpenReadStream()), "image/png", ChangeExt(file.FileName, ".png")); }
        catch (Exception ex) { log.LogError(ex, nameof(ToPng)); return Err(ex); }
    }

    private static IResult ToJpg(
        IFormFile file, ImageCompressionService svc, ILogger<Program> log,
        [FromQuery] int quality = 80)
    {
        try { return Results.File(svc.ConvertToJpg(file.OpenReadStream(), (uint)quality), "image/jpeg", ChangeExt(file.FileName, ".jpg")); }
        catch (Exception ex) { log.LogError(ex, nameof(ToJpg)); return Err(ex); }
    }

    private static IResult ToGif(IFormFile file, ImageCompressionService svc, ILogger<Program> log)
    {
        try { return Results.File(svc.ConvertToGif(file.OpenReadStream()), "image/gif", ChangeExt(file.FileName, ".gif")); }
        catch (Exception ex) { log.LogError(ex, nameof(ToGif)); return Err(ex); }
    }

    private static IResult Resize(
        IFormFile file, ImageCompressionService svc, ILogger<Program> log,
        [FromQuery] int width = 800, [FromQuery] int height = 600,
        [FromQuery] bool maintainAspect = true)
    {
        try { return Results.File(svc.Resize(file.OpenReadStream(), width, height, maintainAspect), Mime(file.FileName), $"resized_{file.FileName}"); }
        catch (Exception ex) { log.LogError(ex, nameof(Resize)); return Err(ex); }
    }

    private static IResult Grayscale(IFormFile file, ImageCompressionService svc, ILogger<Program> log)
    {
        try { return Results.File(svc.ConvertToGrayscale(file.OpenReadStream(), file.FileName), Mime(file.FileName), $"grayscale_{file.FileName}"); }
        catch (Exception ex) { log.LogError(ex, nameof(Grayscale)); return Err(ex); }
    }

    private static IResult Flip(IFormFile file, ImageCompressionService svc, ILogger<Program> log)
    {
        try { return Results.File(svc.Flip(file.OpenReadStream()), Mime(file.FileName), $"flipped_{file.FileName}"); }
        catch (Exception ex) { log.LogError(ex, nameof(Flip)); return Err(ex); }
    }

    private static IResult Flop(IFormFile file, ImageCompressionService svc, ILogger<Program> log)
    {
        try { return Results.File(svc.Flop(file.OpenReadStream()), Mime(file.FileName), $"mirrored_{file.FileName}"); }
        catch (Exception ex) { log.LogError(ex, nameof(Flop)); return Err(ex); }
    }

    private static IResult RotateImg(
        IFormFile file, ImageCompressionService svc, ILogger<Program> log,
        [FromQuery] double degrees = 90)
    {
        try { return Results.File(svc.RotateImage(file.OpenReadStream(), degrees), Mime(file.FileName), $"rotated_{file.FileName}"); }
        catch (Exception ex) { log.LogError(ex, nameof(RotateImg)); return Err(ex); }
    }

    private static IResult CropImg(
        IFormFile file, ImageCompressionService svc, ILogger<Program> log,
        [FromQuery] int x = 0, [FromQuery] int y = 0,
        [FromQuery] int width = 800, [FromQuery] int height = 600)
    {
        try { return Results.File(svc.CropImage(file.OpenReadStream(), x, y, width, height), Mime(file.FileName), $"cropped_{file.FileName}"); }
        catch (Exception ex) { log.LogError(ex, nameof(CropImg)); return Err(ex); }
    }

    private static IResult RemoveBackground(
        IFormFile file, ImageCompressionService svc, ILogger<Program> log,
        [FromQuery] int fuzz = 15)
    {
        try { return Results.File(svc.RemoveBackground(file.OpenReadStream(), fuzz), "image/png", ChangeExt(file.FileName, ".png")); }
        catch (Exception ex) { log.LogError(ex, nameof(RemoveBackground)); return Err(ex); }
    }

    private static IResult WatermarkImg(
        IFormFile file, ImageCompressionService svc, ILogger<Program> log,
        [FromQuery] string text = "SAMPLE",
        [FromQuery] int fontSize = 36,
        [FromQuery] int opacity = 40)
    {
        try { return Results.File(svc.AddTextWatermark(file.OpenReadStream(), text, file.FileName, fontSize, opacity), Mime(file.FileName), $"watermarked_{file.FileName}"); }
        catch (Exception ex) { log.LogError(ex, nameof(WatermarkImg)); return Err(ex); }
    }

    private static async Task<IResult> BulkToWebP(
        IFormFileCollection images, ImageCompressionService svc, ILogger<Program> log)
    {
        if (images.Count == 0) return Results.BadRequest(new { message = "No images uploaded." });
        try
        {
            var dir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "webp");
            await svc.BulkConvertToWebP(images, dir);
            return Results.Ok(new { message = $"Converted {images.Count} image(s) to WebP." });
        }
        catch (Exception ex) { log.LogError(ex, nameof(BulkToWebP)); return Err(ex); }
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static string Mime(string fileName) =>
        Path.GetExtension(fileName).ToLowerInvariant() switch
        {
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png"            => "image/png",
            ".gif"            => "image/gif",
            ".webp"           => "image/webp",
            _                 => "application/octet-stream"
        };

    private static string ChangeExt(string fileName, string ext)
        => Path.GetFileNameWithoutExtension(fileName) + ext;

    private static IResult Err(Exception ex)
    {
        if (ex is MagickException or ArgumentException or FormatException or IOException)
        {
            return Results.BadRequest(new { message = ex.Message });
        }

        return Results.Problem(ex.Message);
    }
}
