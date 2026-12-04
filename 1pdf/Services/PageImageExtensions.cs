using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace _1pdf.Services;

public static class PageImageExtensions
{
    /// <summary>
    /// Copies rendered PDF pixels into an Avalonia bitmap.
    /// </summary>
    public static WriteableBitmap ToBitmap(this PageImage image)
    {
        var bitmap = new WriteableBitmap(
            new PixelSize(image.Width, image.Height), new Vector(96, 96),
            PixelFormat.Bgra8888, AlphaFormat.Premul);

        using var buffer = bitmap.Lock();
        int rowBytes = image.Width * 4;
        for (int y = 0; y < image.Height; y++)
        {
            Marshal.Copy(image.Pixels, y * image.Stride, buffer.Address + y * buffer.RowBytes, rowBytes);
        }

        return bitmap;
    }
}
