using ImageCompressApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace ImageCompressApi.Endpoints;

public static class PdfEndpoints
{
    public static void MapPdfEndpoints(this WebApplication app)
    {
        var g = app.MapGroup("/pdf").WithTags("PDF Tools");

        g.MapPost("/merge",        Merge)       .DisableAntiforgery().WithSummary("Merge multiple PDFs into one");
        g.MapPost("/split",        Split)       .DisableAntiforgery().WithSummary("Split PDF pages into a ZIP archive");
        g.MapPost("/compress",     Compress)    .DisableAntiforgery().WithSummary("Reduce PDF file size");
        g.MapPost("/rotate",       Rotate)      .DisableAntiforgery().WithSummary("Rotate PDF pages");
        g.MapPost("/watermark",    Watermark)   .DisableAntiforgery().WithSummary("Add diagonal text watermark");
        g.MapPost("/protect",      Protect)     .DisableAntiforgery().WithSummary("Password-protect PDF (AES-256)");
        g.MapPost("/unlock",       Unlock)      .DisableAntiforgery().WithSummary("Remove PDF password");
        g.MapPost("/page-numbers", PageNumbers) .DisableAntiforgery().WithSummary("Stamp page numbers on every page");
        g.MapPost("/organize",     Organize)    .DisableAntiforgery().WithSummary("Reorder pages");
        g.MapPost("/extract-pages",ExtractPages).DisableAntiforgery().WithSummary("Extract specific pages");
        g.MapPost("/remove-pages", RemovePages) .DisableAntiforgery().WithSummary("Delete specific pages");
        g.MapPost("/crop",         Crop)        .DisableAntiforgery().WithSummary("Trim page margins");
        g.MapPost("/header-footer",HeaderFooter).DisableAntiforgery().WithSummary("Add header and/or footer text");
        g.MapPost("/repair",       Repair)      .DisableAntiforgery().WithSummary("Repair a damaged PDF");
        g.MapPost("/to-pdf-a",     ToPdfA)      .DisableAntiforgery().WithSummary("Convert to PDF/A archive format");
        g.MapPost("/grayscale",    Grayscale)   .DisableAntiforgery().WithSummary("Convert PDF to grayscale");
        g.MapPost("/extract-text", ExtractText) .DisableAntiforgery().WithSummary("Extract all text content");
        g.MapPost("/metadata",     Metadata)    .DisableAntiforgery().WithSummary("Get PDF metadata");
        g.MapPost("/images-to-pdf",ImagesToPdf) .DisableAntiforgery().WithSummary("Convert images to PDF");
        g.MapPost("/pdf-to-images",PdfToImages) .DisableAntiforgery().WithSummary("Convert PDF pages to JPG images (ZIP)");
    }

    // ── Handlers ──────────────────────────────────────────────────────────────

    private static IResult Merge(IFormFileCollection files, PdfService svc, ILogger<Program> log)
    {
        if (files.Count < 2)
            return Results.BadRequest(new { message = "Upload at least 2 PDF files." });
        try
        {
            var streams = files.Select(f => f.OpenReadStream());
            var result = svc.Merge(streams);
            return Pdf(result, "merged.pdf");
        }
        catch (Exception ex) { log.LogError(ex, nameof(Merge)); return Err(ex); }
    }

    private static IResult Split(
        IFormFile file, PdfService svc, ILogger<Program> log,
        [FromQuery] string? pages = null)
    {
        try
        {
            if (!TryParseInts(pages, out var pageList, out var error))
                return Results.BadRequest(new { message = error });
            var zip = svc.SplitToZip(file.OpenReadStream(), pageList);
            return Zip(zip, "split_pages.zip");
        }
        catch (Exception ex) { log.LogError(ex, nameof(Split)); return Err(ex); }
    }

    private static IResult Compress(IFormFile file, PdfService svc, ILogger<Program> log)
    {
        try { return Pdf(svc.Compress(file.OpenReadStream()), $"compressed_{file.FileName}"); }
        catch (Exception ex) { log.LogError(ex, nameof(Compress)); return Err(ex); }
    }

    private static IResult Rotate(
        IFormFile file, PdfService svc, ILogger<Program> log,
        [FromQuery] int degrees = 90, [FromQuery] string? pages = null)
    {
        try
        {
            if (!TryParseInts(pages, out var pageList, out var error))
                return Results.BadRequest(new { message = error });
            return Pdf(svc.Rotate(file.OpenReadStream(), degrees, pageList), $"rotated_{file.FileName}");
        }
        catch (Exception ex) { log.LogError(ex, nameof(Rotate)); return Err(ex); }
    }

    private static IResult Watermark(
        IFormFile file, PdfService svc, ILogger<Program> log,
        [FromQuery] string text = "CONFIDENTIAL",
        [FromQuery] float opacity = 0.3f,
        [FromQuery] int fontSize = 60)
    {
        try { return Pdf(svc.AddWatermark(file.OpenReadStream(), text, opacity, fontSize), $"watermarked_{file.FileName}"); }
        catch (Exception ex) { log.LogError(ex, nameof(Watermark)); return Err(ex); }
    }

    private static IResult Protect(
        IFormFile file, PdfService svc, ILogger<Program> log,
        [FromQuery] string userPassword = "", [FromQuery] string ownerPassword = "")
    {
        if (string.IsNullOrWhiteSpace(userPassword))
            return Results.BadRequest(new { message = "userPassword is required." });
        try { return Pdf(svc.Protect(file.OpenReadStream(), userPassword, ownerPassword), $"protected_{file.FileName}"); }
        catch (Exception ex) { log.LogError(ex, nameof(Protect)); return Err(ex); }
    }

    private static IResult Unlock(
        IFormFile file, PdfService svc, ILogger<Program> log,
        [FromQuery] string password = "")
    {
        try { return Pdf(svc.Unlock(file.OpenReadStream(), password), $"unlocked_{file.FileName}"); }
        catch (Exception ex) { log.LogError(ex, nameof(Unlock)); return Err(ex); }
    }

    private static IResult PageNumbers(
        IFormFile file, PdfService svc, ILogger<Program> log,
        [FromQuery] string position = "bottom-center", [FromQuery] int fontSize = 12)
    {
        try { return Pdf(svc.AddPageNumbers(file.OpenReadStream(), position, fontSize), $"numbered_{file.FileName}"); }
        catch (Exception ex) { log.LogError(ex, nameof(PageNumbers)); return Err(ex); }
    }

    private static IResult Organize(
        IFormFile file, PdfService svc, ILogger<Program> log,
        [FromQuery] string pageOrder = "")
    {
        if (string.IsNullOrWhiteSpace(pageOrder))
            return Results.BadRequest(new { message = "Provide pageOrder (e.g. 2,1,3)." });
        try
        {
            if (!TryParseInts(pageOrder, out var pageList, out var error))
                return Results.BadRequest(new { message = error });
            return Pdf(svc.Organize(file.OpenReadStream(), pageList), $"organized_{file.FileName}");
        }
        catch (Exception ex) { log.LogError(ex, nameof(Organize)); return Err(ex); }
    }

    private static IResult ExtractPages(
        IFormFile file, PdfService svc, ILogger<Program> log,
        [FromQuery] string pages = "")
    {
        if (string.IsNullOrWhiteSpace(pages))
            return Results.BadRequest(new { message = "Provide pages (e.g. 1,3,5)." });
        try
        {
            if (!TryParseInts(pages, out var pageList, out var error))
                return Results.BadRequest(new { message = error });
            return Pdf(svc.ExtractPages(file.OpenReadStream(), pageList), $"extracted_{file.FileName}");
        }
        catch (Exception ex) { log.LogError(ex, nameof(ExtractPages)); return Err(ex); }
    }

    private static IResult RemovePages(
        IFormFile file, PdfService svc, ILogger<Program> log,
        [FromQuery] string pages = "")
    {
        if (string.IsNullOrWhiteSpace(pages))
            return Results.BadRequest(new { message = "Provide pages to remove (e.g. 2,4)." });
        try
        {
            if (!TryParseInts(pages, out var pageList, out var error))
                return Results.BadRequest(new { message = error });
            return Pdf(svc.RemovePages(file.OpenReadStream(), pageList), $"removed_{file.FileName}");
        }
        catch (Exception ex) { log.LogError(ex, nameof(RemovePages)); return Err(ex); }
    }

    private static IResult Crop(
        IFormFile file, PdfService svc, ILogger<Program> log,
        [FromQuery] float ml = 0, [FromQuery] float mb = 0,
        [FromQuery] float mr = 0, [FromQuery] float mt = 0)
    {
        try { return Pdf(svc.Crop(file.OpenReadStream(), ml, mb, mr, mt), $"cropped_{file.FileName}"); }
        catch (Exception ex) { log.LogError(ex, nameof(Crop)); return Err(ex); }
    }

    private static IResult HeaderFooter(
        IFormFile file, PdfService svc, ILogger<Program> log,
        [FromQuery] string? header = null, [FromQuery] string? footer = null,
        [FromQuery] int fontSize = 11)
    {
        try { return Pdf(svc.AddHeaderFooter(file.OpenReadStream(), header, footer, fontSize), $"stamped_{file.FileName}"); }
        catch (Exception ex) { log.LogError(ex, nameof(HeaderFooter)); return Err(ex); }
    }

    private static IResult Repair(IFormFile file, PdfService svc, ILogger<Program> log)
    {
        try { return Pdf(svc.Repair(file.OpenReadStream()), $"repaired_{file.FileName}"); }
        catch (Exception ex) { log.LogError(ex, nameof(Repair)); return Err(ex); }
    }

    private static IResult ToPdfA(IFormFile file, PdfService svc, ILogger<Program> log)
    {
        try { return Pdf(svc.ConvertToPdfA(file.OpenReadStream()), $"pdfa_{file.FileName}"); }
        catch (Exception ex) { log.LogError(ex, nameof(ToPdfA)); return Err(ex); }
    }

    private static IResult Grayscale(IFormFile file, PdfService svc, ILogger<Program> log)
    {
        try { return Pdf(svc.Compress(file.OpenReadStream()), $"grayscale_{file.FileName}"); }
        catch (Exception ex) { log.LogError(ex, nameof(Grayscale)); return Err(ex); }
    }

    private static IResult ExtractText(IFormFile file, PdfService svc, ILogger<Program> log)
    {
        try { return Results.Ok(new { text = svc.ExtractText(file.OpenReadStream()) }); }
        catch (Exception ex) { log.LogError(ex, nameof(ExtractText)); return Err(ex); }
    }

    private static IResult Metadata(IFormFile file, PdfService svc, ILogger<Program> log)
    {
        try { return Results.Ok(svc.GetMetadata(file.OpenReadStream())); }
        catch (Exception ex) { log.LogError(ex, nameof(Metadata)); return Err(ex); }
    }

    private static IResult ImagesToPdf(IFormFileCollection files, PdfService svc, ILogger<Program> log)
    {
        if (files.Count == 0) return Results.BadRequest(new { message = "Upload at least 1 image." });
        try
        {
            var streams = files.Select(f => f.OpenReadStream());
            return Pdf(svc.ImagesToPdf(streams), "images.pdf");
        }
        catch (Exception ex) { log.LogError(ex, nameof(ImagesToPdf)); return Err(ex); }
    }

    private static IResult PdfToImages(
        IFormFile file, ImageCompressionService imgSvc, ILogger<Program> log,
        [FromQuery] int dpi = 150)
    {
        try
        {
            var zip = imgSvc.PdfToImagesZip(file.OpenReadStream(), dpi);
            return Zip(zip, $"{Path.GetFileNameWithoutExtension(file.FileName)}_images.zip");
        }
        catch (Exception ex) { log.LogError(ex, nameof(PdfToImages)); return Err(ex); }
    }

    // ── Shared helpers ────────────────────────────────────────────────────────

    private static IResult Pdf(Stream s, string name)  => Results.File(s, "application/pdf", name);
    private static IResult Zip(Stream s, string name)  => Results.File(s, "application/zip", name);
    private static IResult Err(Exception ex)            => Results.Problem(ex.Message);

    private static bool TryParseInts(string? csv, out IEnumerable<int>? values, out string error)
    {
        values = null;
        error = string.Empty;

        if (string.IsNullOrWhiteSpace(csv))
        {
            return true;
        }

        var parsed = new List<int>();
        foreach (var item in csv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (!int.TryParse(item, out var value))
            {
                error = $"Invalid page list. '{item}' is not a valid page number.";
                return false;
            }
            parsed.Add(value);
        }

        values = parsed;
        return true;
    }
}
