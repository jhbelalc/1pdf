using System.Drawing;
using PDFtoImage;
using PDFtoImage.Exceptions;
using SkiaSharp;

namespace _1pdf.Services;

/// <summary>
/// A rendered page as raw pixels: premultiplied BGRA, 4 bytes per pixel,
/// rows of <see cref="Stride"/> bytes. UI layers wrap it in their own
/// bitmap type without depending on SkiaSharp.
/// </summary>
public sealed record PageImage(int Width, int Height, int Stride, byte[] Pixels);

/// <summary>
/// Result of a page render request, including page-count metadata.
/// </summary>
public sealed record PreviewResult(PageImage? Image, int TotalPages, bool IsValidPage);

/// <summary>
/// Renders PDF pages using an up-to-date PDFium build (through the
/// PDFtoImage package). Cross-platform and free of UI dependencies.
/// </summary>
/// <remarks>
/// PDFium is not thread-safe, so every native call is serialized
/// through a single lock. Files are opened per call with a read-only,
/// shareable stream so they are never kept locked by the application.
/// </remarks>
public static class PdfRenderService
{
    private static readonly Lock PdfiumLock = new();

    /// <summary>
    /// Returns true when the file opens with the given password (or with
    /// no password), false when a (correct) password is required.
    /// Any other failure (corrupt file, I/O error, ...) is rethrown.
    /// </summary>
    public static bool CanOpen(string filePath, string? password)
    {
        try
        {
            GetPageCount(filePath, password);
            return true;
        }
        catch (PdfPasswordProtectedException)
        {
            return false;
        }
    }

    public static int GetPageCount(string filePath, string? password)
    {
        using var stream = OpenRead(filePath);
        lock (PdfiumLock)
        {
            return Conversion.GetPageCount(stream, leaveOpen: false, password);
        }
    }

    /// <summary>
    /// Returns the size of every page, in PDF points.
    /// </summary>
    public static IReadOnlyList<SizeF> GetPageSizes(string filePath, string? password)
    {
        using var stream = OpenRead(filePath);
        lock (PdfiumLock)
        {
            return [.. Conversion.GetPageSizes(stream, leaveOpen: false, password)];
        }
    }

    /// <summary>
    /// Renders a page (0-based index) to an image of exactly the given size.
    /// </summary>
    public static PageImage RenderPage(string filePath, int pageIndex, int width, int height, string? password)
    {
        var options = new RenderOptions
        {
            Width = Math.Max(1, width),
            Height = Math.Max(1, height),
            WithAspectRatio = false,
            WithAnnotations = true,
            WithFormFill = true,
            AntiAliasing = PdfAntiAliasing.All,
            BackgroundColor = SKColors.White,
        };

        using var stream = OpenRead(filePath);
        SKBitmap bitmap;
        lock (PdfiumLock)
        {
            bitmap = Conversion.ToImage(stream, pageIndex, leaveOpen: false, password, options);
        }

        using (bitmap)
        {
            return ToPageImage(bitmap);
        }
    }

    /// <summary>
    /// Renders a single page (1-based) scaled to fit inside the given box,
    /// keeping the page's aspect ratio.
    /// </summary>
    public static PreviewResult RenderPreview(string filePath, int pageNumber, int maxWidth, int maxHeight, string? password)
    {
        var sizes = GetPageSizes(filePath, password);
        if (pageNumber < 1 || pageNumber > sizes.Count)
        {
            return new PreviewResult(null, sizes.Count, IsValidPage: false);
        }

        var (width, height) = FitInside(sizes[pageNumber - 1], maxWidth, maxHeight);
        var image = RenderPage(filePath, pageNumber - 1, width, height, password);
        return new PreviewResult(image, sizes.Count, IsValidPage: true);
    }

    /// <summary>
    /// Largest size with the page's aspect ratio that fits in the box.
    /// </summary>
    public static (int Width, int Height) FitInside(SizeF page, int maxWidth, int maxHeight)
    {
        maxWidth = Math.Max(1, maxWidth);
        maxHeight = Math.Max(1, maxHeight);
        if (page.Width <= 0 || page.Height <= 0) return (maxWidth, maxHeight);

        double scale = Math.Min(maxWidth / page.Width, maxHeight / page.Height);
        return (Math.Max(1, (int)(page.Width * scale)), Math.Max(1, (int)(page.Height * scale)));
    }

    private static FileStream OpenRead(string filePath) =>
        new(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);

    private static PageImage ToPageImage(SKBitmap source)
    {
        if (source.ColorType == SKColorType.Bgra8888 && source.AlphaType == SKAlphaType.Premul)
        {
            return new PageImage(source.Width, source.Height, source.RowBytes, source.Bytes);
        }

        var info = new SKImageInfo(source.Width, source.Height, SKColorType.Bgra8888, SKAlphaType.Premul);
        using var converted = new SKBitmap(info);
        using (var canvas = new SKCanvas(converted))
        {
            canvas.DrawBitmap(source, 0, 0);
        }

        return new PageImage(converted.Width, converted.Height, converted.RowBytes, converted.Bytes);
    }
}
