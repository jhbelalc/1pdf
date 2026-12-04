using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using PDFtoImage;
using PDFtoImage.Exceptions;
using SkiaSharp;

namespace _1pdf.Services;

/// <summary>
/// Result of a page render request, including page-count metadata.
/// </summary>
public sealed record PreviewResult(Image? Image, int TotalPages, bool IsValidPage);

/// <summary>
/// Renders PDF pages to images using an up-to-date PDFium build
/// (through the PDFtoImage package). No UI dependencies beyond
/// returning <see cref="System.Drawing.Image"/> instances.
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
    /// Renders a page (0-based index) to a bitmap of exactly the given size.
    /// </summary>
    public static Bitmap RenderPage(string filePath, int pageIndex, int width, int height, string? password)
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
        SKBitmap skBitmap;
        lock (PdfiumLock)
        {
            skBitmap = Conversion.ToImage(stream, pageIndex, leaveOpen: false, password, options);
        }

        using (skBitmap)
        {
            return ToGdiBitmap(skBitmap);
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

        var fit = FitInside(sizes[pageNumber - 1], maxWidth, maxHeight);
        var image = RenderPage(filePath, pageNumber - 1, fit.Width, fit.Height, password);
        return new PreviewResult(image, sizes.Count, IsValidPage: true);
    }

    /// <summary>
    /// Largest size with the page's aspect ratio that fits in the box.
    /// </summary>
    public static Size FitInside(SizeF page, int maxWidth, int maxHeight)
    {
        maxWidth = Math.Max(1, maxWidth);
        maxHeight = Math.Max(1, maxHeight);
        if (page.Width <= 0 || page.Height <= 0) return new Size(maxWidth, maxHeight);

        double scale = Math.Min(maxWidth / page.Width, maxHeight / page.Height);
        return new Size(
            Math.Max(1, (int)(page.Width * scale)),
            Math.Max(1, (int)(page.Height * scale)));
    }

    private static FileStream OpenRead(string filePath) =>
        new(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);

    /// <summary>
    /// Copies a Skia bitmap into a GDI+ bitmap so WinForms controls can show it.
    /// </summary>
    private static Bitmap ToGdiBitmap(SKBitmap source)
    {
        SKBitmap? converted = null;
        if (source.ColorType != SKColorType.Bgra8888)
        {
            converted = source.Copy(SKColorType.Bgra8888)
                ?? throw new InvalidOperationException("Unsupported pixel format.");
        }

        var pixelsSource = converted ?? source;
        try
        {
            int width = pixelsSource.Width;
            int height = pixelsSource.Height;
            var format = pixelsSource.AlphaType == SKAlphaType.Premul
                ? PixelFormat.Format32bppPArgb
                : PixelFormat.Format32bppArgb;

            var bitmap = new Bitmap(width, height, format);
            var data = bitmap.LockBits(new Rectangle(0, 0, width, height), ImageLockMode.WriteOnly, format);
            try
            {
                byte[] pixels = pixelsSource.Bytes;
                int rowBytes = width * 4;
                for (int y = 0; y < height; y++)
                {
                    Marshal.Copy(pixels, y * pixelsSource.RowBytes, data.Scan0 + y * data.Stride, rowBytes);
                }
            }
            finally
            {
                bitmap.UnlockBits(data);
            }

            return bitmap;
        }
        finally
        {
            converted?.Dispose();
        }
    }
}
