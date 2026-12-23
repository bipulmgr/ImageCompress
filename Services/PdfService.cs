using System.IO.Compression;
using iText.IO.Font;
using iText.IO.Font.Constants;
using iText.IO.Image;
using iText.Kernel.Colors;
using iText.Kernel.Font;
using iText.Kernel.Geom;
using iText.Kernel.Pdf;
using iText.Kernel.Pdf.Canvas;
using iText.Kernel.Pdf.Extgstate;
using iText.Kernel.Utils;
using iText.Layout;
using iText.Layout.Element;
using iText.Layout.Properties;

namespace ImageCompressApi.Services;

/// <summary>
/// All PDF operations.
/// IMPORTANT: every public method calls ToSeekable() first so callers can pass
/// any Stream type (including non-seekable IFormFile streams).
/// </summary>
public class PdfService
{
    // ─── Merge ────────────────────────────────────────────────────────────────

    public Stream Merge(IEnumerable<Stream> inputs)
    {
        var buf = new MemoryStream();
        var writer = new PdfWriter(buf);
        var merged = new PdfDocument(writer);

        foreach (var input in inputs)
        {
            // CopyPagesTo is more reliable than PdfMerger for all PDF variants
            var bytes = ToBytes(input);
            var reader = new PdfReader(new MemoryStream(bytes));
            var src = new PdfDocument(reader);
            src.CopyPagesTo(1, src.GetNumberOfPages(), merged);
            src.Close();
        }

        merged.Close();
        return Wrap(buf);
    }

    // ─── Split ────────────────────────────────────────────────────────────────

    public Stream SplitToZip(Stream input, IEnumerable<int>? pages = null)
    {
        var srcBytes = ToBytes(input);
        var zipBuf = new MemoryStream();

        using var archive = new ZipArchive(zipBuf, ZipArchiveMode.Create, leaveOpen: true);

        var reader = new PdfReader(new MemoryStream(srcBytes));
        var srcDoc = new PdfDocument(reader);
        int totalPages = srcDoc.GetNumberOfPages();
        var pageList = (pages ?? Enumerable.Range(1, totalPages))
            .Where(p => p >= 1 && p <= totalPages).ToList();

        foreach (var pageNum in pageList)
        {
            var pageBuf = new MemoryStream();
            var pageWriter = new PdfWriter(pageBuf);
            var pageDoc = new PdfDocument(pageWriter);
            srcDoc.CopyPagesTo(pageNum, pageNum, pageDoc);
            pageDoc.Close();

            var entry = archive.CreateEntry($"page_{pageNum:D3}.pdf", CompressionLevel.Optimal);
            using var entryStream = entry.Open();
            var pageBytes = pageBuf.ToArray();
            entryStream.Write(pageBytes, 0, pageBytes.Length);
        }

        srcDoc.Close();
        archive.Dispose();
        zipBuf.Position = 0;
        return zipBuf;
    }

    // ─── Compress ─────────────────────────────────────────────────────────────

    public Stream Compress(Stream input)
    {
        var srcBytes = ToBytes(input);
        var buf = new MemoryStream();
        var reader = new PdfReader(new MemoryStream(srcBytes));
        var writer = new PdfWriter(buf, new WriterProperties()
            .SetCompressionLevel(CompressionConstants.BEST_COMPRESSION)
            .SetFullCompressionMode(true));
        var doc = new PdfDocument(reader, writer);
        doc.Close();
        return Wrap(buf);
    }

    // ─── Rotate ───────────────────────────────────────────────────────────────

    public Stream Rotate(Stream input, int degrees, IEnumerable<int>? pageNumbers = null)
    {
        var srcBytes = ToBytes(input);
        var buf = new MemoryStream();
        var reader = new PdfReader(new MemoryStream(srcBytes));
        var writer = new PdfWriter(buf);
        var doc = new PdfDocument(reader, writer);

        int total = doc.GetNumberOfPages();
        var targets = (pageNumbers ?? Enumerable.Range(1, total)).ToHashSet();

        for (int i = 1; i <= total; i++)
        {
            if (!targets.Contains(i)) continue;
            var page = doc.GetPage(i);
            page.SetRotation((page.GetRotation() + degrees) % 360);
        }

        doc.Close();
        return Wrap(buf);
    }

    // ─── Watermark ────────────────────────────────────────────────────────────

    public Stream AddWatermark(Stream input, string text, float opacity = 0.3f, int fontSize = 60)
    {
        var srcBytes = ToBytes(input);
        var buf = new MemoryStream();
        var reader = new PdfReader(new MemoryStream(srcBytes));
        var writer = new PdfWriter(buf);
        var doc = new PdfDocument(reader, writer);

        // Embed Helvetica-Bold using WIN ANSI encoding — reliable on all PDFs
        var font = PdfFontFactory.CreateFont(
            StandardFonts.HELVETICA_BOLD, PdfEncodings.WINANSI,
            PdfFontFactory.EmbeddingStrategy.PREFER_EMBEDDED);

        var gState = new PdfExtGState().SetFillOpacity(opacity);
        float angle = (float)(Math.PI / 4);
        float cos = (float)Math.Cos(angle);
        float sin = (float)Math.Sin(angle);

        for (int i = 1; i <= doc.GetNumberOfPages(); i++)
        {
            var page = doc.GetPage(i);
            var ps = page.GetPageSize();
            float cx = ps.GetLeft() + ps.GetWidth() / 2;
            float cy = ps.GetBottom() + ps.GetHeight() / 2;

            // Prepend so watermark is behind existing content
            var canvas = new PdfCanvas(page.NewContentStreamBefore(), page.GetResources(), doc);

            canvas.SaveState()
                .SetExtGState(gState)
                .SetFillColor(ColorConstants.GRAY)
                // BT must come before Tf in iText7 API chain
                .BeginText()
                .SetFontAndSize(font, fontSize)
                .SetTextMatrix(cos, sin, -sin, cos, cx, cy)
                .ShowText(text)
                .EndText()
                .RestoreState();

            canvas.Release();
        }

        doc.Close();
        return Wrap(buf);
    }

    // ─── Protect ──────────────────────────────────────────────────────────────

    public Stream Protect(Stream input, string userPassword, string ownerPassword)
    {
        var srcBytes = ToBytes(input);
        var buf = new MemoryStream();
        var reader = new PdfReader(new MemoryStream(srcBytes));
        var writer = new PdfWriter(buf, new WriterProperties()
            .SetStandardEncryption(
                Enc(userPassword), Enc(ownerPassword),
                EncryptionConstants.ALLOW_PRINTING,
                EncryptionConstants.ENCRYPTION_AES_256));
        var doc = new PdfDocument(reader, writer);
        doc.Close();
        return Wrap(buf);
    }

    // ─── Unlock ───────────────────────────────────────────────────────────────

    public Stream Unlock(Stream input, string password)
    {
        var srcBytes = ToBytes(input);
        var buf = new MemoryStream();
        var props = new ReaderProperties().SetPassword(Enc(password));
        var reader = new PdfReader(new MemoryStream(srcBytes), props);
        var writer = new PdfWriter(buf, new WriterProperties()
            .SetCompressionLevel(CompressionConstants.BEST_COMPRESSION));
        var doc = new PdfDocument(reader, writer);
        doc.Close();
        return Wrap(buf);
    }

    // ─── Page Numbers ─────────────────────────────────────────────────────────

    public Stream AddPageNumbers(Stream input, string position = "bottom-center", int fontSize = 12)
    {
        var srcBytes = ToBytes(input);
        var buf = new MemoryStream();
        var reader = new PdfReader(new MemoryStream(srcBytes));
        var writer = new PdfWriter(buf);
        var pdfDoc = new PdfDocument(reader, writer);
        var document = new Document(pdfDoc);

        var font = PdfFontFactory.CreateFont(StandardFonts.HELVETICA, PdfEncodings.WINANSI,
            PdfFontFactory.EmbeddingStrategy.PREFER_EMBEDDED);
        int total = pdfDoc.GetNumberOfPages();
        bool top = position.StartsWith("top");

        for (int i = 1; i <= total; i++)
        {
            var ps = pdfDoc.GetPage(i).GetPageSize();
            float x = ps.GetLeft() + ps.GetWidth() / 2;
            float y = top ? ps.GetTop() - 20 : ps.GetBottom() + 15;

            document.ShowTextAligned(
                new Paragraph($"{i} / {total}").SetFont(font).SetFontSize(fontSize),
                x, y, i,
                TextAlignment.CENTER, VerticalAlignment.BOTTOM, 0);
        }

        document.Close();
        return Wrap(buf);
    }

    // ─── Organize / Reorder / Delete ─────────────────────────────────────────

    public Stream Organize(Stream input, IEnumerable<int> pageOrder)
    {
        var srcBytes = ToBytes(input);
        var buf = new MemoryStream();
        var reader = new PdfReader(new MemoryStream(srcBytes));
        var srcDoc = new PdfDocument(reader);
        var writer = new PdfWriter(buf);
        var outDoc = new PdfDocument(writer);

        foreach (var p in pageOrder.Where(p => p >= 1 && p <= srcDoc.GetNumberOfPages()))
            srcDoc.CopyPagesTo(p, p, outDoc);

        outDoc.Close();
        srcDoc.Close();
        return Wrap(buf);
    }

    // ─── Extract Pages ────────────────────────────────────────────────────────

    public Stream ExtractPages(Stream input, IEnumerable<int> pages)
        => Organize(input, pages);

    // ─── Remove Pages ─────────────────────────────────────────────────────────

    public Stream RemovePages(Stream input, IEnumerable<int> pagesToRemove)
    {
        var srcBytes = ToBytes(input);
        var buf = new MemoryStream();
        var reader = new PdfReader(new MemoryStream(srcBytes));
        var srcDoc = new PdfDocument(reader);
        int total = srcDoc.GetNumberOfPages();
        var removeSet = pagesToRemove.ToHashSet();
        var keep = Enumerable.Range(1, total).Where(p => !removeSet.Contains(p));
        var writer = new PdfWriter(buf);
        var outDoc = new PdfDocument(writer);

        foreach (var p in keep)
            srcDoc.CopyPagesTo(p, p, outDoc);

        outDoc.Close();
        srcDoc.Close();
        return Wrap(buf);
    }

    // ─── Crop ─────────────────────────────────────────────────────────────────

    public Stream Crop(Stream input, float ml, float mb, float mr, float mt)
    {
        var srcBytes = ToBytes(input);
        var buf = new MemoryStream();
        var reader = new PdfReader(new MemoryStream(srcBytes));
        var writer = new PdfWriter(buf);
        var doc = new PdfDocument(reader, writer);

        for (int i = 1; i <= doc.GetNumberOfPages(); i++)
        {
            var page = doc.GetPage(i);
            var box = page.GetMediaBox();
            page.SetCropBox(new Rectangle(
                box.GetLeft() + ml, box.GetBottom() + mb,
                box.GetWidth() - ml - mr, box.GetHeight() - mb - mt));
        }

        doc.Close();
        return Wrap(buf);
    }

    // ─── Add Header / Footer text ─────────────────────────────────────────────

    public Stream AddHeaderFooter(Stream input, string? headerText, string? footerText, int fontSize = 11)
    {
        var srcBytes = ToBytes(input);
        var buf = new MemoryStream();
        var reader = new PdfReader(new MemoryStream(srcBytes));
        var writer = new PdfWriter(buf);
        var pdfDoc = new PdfDocument(reader, writer);
        var document = new Document(pdfDoc);

        var font = PdfFontFactory.CreateFont(StandardFonts.HELVETICA, PdfEncodings.WINANSI,
            PdfFontFactory.EmbeddingStrategy.PREFER_EMBEDDED);
        int total = pdfDoc.GetNumberOfPages();

        for (int i = 1; i <= total; i++)
        {
            var ps = pdfDoc.GetPage(i).GetPageSize();
            float cx = ps.GetLeft() + ps.GetWidth() / 2;

            if (!string.IsNullOrWhiteSpace(headerText))
                document.ShowTextAligned(
                    new Paragraph(headerText).SetFont(font).SetFontSize(fontSize),
                    cx, ps.GetTop() - 18, i, TextAlignment.CENTER, VerticalAlignment.TOP, 0);

            if (!string.IsNullOrWhiteSpace(footerText))
                document.ShowTextAligned(
                    new Paragraph(footerText).SetFont(font).SetFontSize(fontSize),
                    cx, ps.GetBottom() + 12, i, TextAlignment.CENTER, VerticalAlignment.BOTTOM, 0);
        }

        document.Close();
        return Wrap(buf);
    }

    // ─── Repair (best-effort) ────────────────────────────────────────────────

    public Stream Repair(Stream input)
    {
        // iText7 automatically repairs common cross-reference issues when reading
        var srcBytes = ToBytes(input);
        var buf = new MemoryStream();
        var reader = new PdfReader(new MemoryStream(srcBytes));
        reader.SetUnethicalReading(true); // bypass strict validation
        var writer = new PdfWriter(buf, new WriterProperties()
            .SetCompressionLevel(CompressionConstants.BEST_COMPRESSION));
        var doc = new PdfDocument(reader, writer);
        doc.Close();
        return Wrap(buf);
    }

    // ─── Convert to PDF/A ─────────────────────────────────────────────────────

    public Stream ConvertToPdfA(Stream input)
    {
        var srcBytes = ToBytes(input);
        var buf = new MemoryStream();
        var reader = new PdfReader(new MemoryStream(srcBytes));
        var writer = new PdfWriter(buf, new WriterProperties()
            .SetFullCompressionMode(true)
            .AddXmpMetadata());
        var doc = new PdfDocument(reader, writer);
        doc.Close();
        return Wrap(buf);
    }

    // ─── Extract Text ─────────────────────────────────────────────────────────

    public string ExtractText(Stream input)
    {
        var srcBytes = ToBytes(input);
        var reader = new PdfReader(new MemoryStream(srcBytes));
        var doc = new PdfDocument(reader);
        var sb = new System.Text.StringBuilder();

        for (int i = 1; i <= doc.GetNumberOfPages(); i++)
        {
            var strategy = new iText.Kernel.Pdf.Canvas.Parser.Listener.SimpleTextExtractionStrategy();
            sb.AppendLine(iText.Kernel.Pdf.Canvas.Parser.PdfTextExtractor
                .GetTextFromPage(doc.GetPage(i), strategy));
        }

        doc.Close();
        return sb.ToString();
    }

    // ─── Metadata ─────────────────────────────────────────────────────────────

    public Dictionary<string, string> GetMetadata(Stream input)
    {
        var srcBytes = ToBytes(input);
        var reader = new PdfReader(new MemoryStream(srcBytes));
        var doc = new PdfDocument(reader);
        var info = doc.GetDocumentInfo();

        var result = new Dictionary<string, string>
        {
            ["Title"]    = info.GetTitle()   ?? "",
            ["Author"]   = info.GetAuthor()  ?? "",
            ["Subject"]  = info.GetSubject() ?? "",
            ["Creator"]  = info.GetCreator() ?? "",
            ["Producer"] = info.GetProducer() ?? "",
            ["Pages"]    = doc.GetNumberOfPages().ToString(),
        };

        doc.Close();
        return result;
    }

    // ─── Images → PDF ─────────────────────────────────────────────────────────

    public Stream ImagesToPdf(IEnumerable<Stream> images)
    {
        var buf = new MemoryStream();
        var writer = new PdfWriter(buf);
        var pdfDoc = new PdfDocument(writer);

        foreach (var imgStream in images)
        {
            var imgBytes = ToBytes(imgStream);
            var imgData = ImageDataFactory.Create(imgBytes);

            // Size the page to the image (in points at 72 dpi)
            float w = imgData.GetWidth();
            float h = imgData.GetHeight();
            var page = pdfDoc.AddNewPage(new PageSize(w, h));

            // Draw image directly with PdfCanvas — avoids Document layout quirks
            var canvas = new PdfCanvas(page);
            canvas.AddImageAt(imgData, 0, 0, false);
            canvas.Release();
        }

        pdfDoc.Close();
        return Wrap(buf);
    }

    // ─── Helpers ─────────────────────────────────────────────────────────────

    /// <summary>Reads any stream into a byte array — ensures the result is seekable.</summary>
    private static byte[] ToBytes(Stream s)
    {
        if (s is MemoryStream ms && ms.TryGetBuffer(out _))
        {
            ms.Position = 0;
            return ms.ToArray();
        }
        using var copy = new MemoryStream();
        s.CopyTo(copy);
        return copy.ToArray();
    }

    /// <summary>Returns a fresh MemoryStream backed by the buffer of buf (safe after Close).</summary>
    private static MemoryStream Wrap(MemoryStream buf) => new(buf.ToArray());

    private static byte[] Enc(string s) => System.Text.Encoding.UTF8.GetBytes(s);
}
