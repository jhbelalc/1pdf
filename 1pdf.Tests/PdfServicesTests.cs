using _1pdf.Services;
using iText.Kernel.Geom;
using Path = System.IO.Path;

namespace _1pdf.Tests;

public class PdfServicesTests : IDisposable
{
    private readonly TestPdf _pdf = new();

    public void Dispose() => _pdf.Dispose();

    [Fact]
    public void Merge_ConcatenatesPagesInOrder_IncludingProtectedFiles()
    {
        string a = _pdf.Create("a.pdf", 2);
        string b = _pdf.Create("b.pdf", 3, password: "secret");
        string output = Path.Combine(_pdf.Folder, "out.pdf");

        new PdfMergeService().Merge([a, b], output, f => f == b ? "secret" : null);

        Assert.Equal(5, PdfRenderService.GetPageCount(output, null));
        Assert.Empty(Directory.GetFiles(_pdf.Folder, "*.tmp"));
    }

    [Fact]
    public void Merge_RefusesToOverwriteAnInputFile()
    {
        string a = _pdf.Create("a.pdf", 1);
        string b = _pdf.Create("b.pdf", 1);
        long before = new FileInfo(a).Length;

        Assert.Throws<InvalidOperationException>(() => new PdfMergeService().Merge([a, b], a.ToUpperInvariant()));
        Assert.Equal(before, new FileInfo(a).Length);
    }

    [Fact]
    public void Merge_FailureKeepsExistingOutputUntouched()
    {
        string a = _pdf.Create("a.pdf", 1);
        string broken = System.IO.Path.Combine(_pdf.Folder, "broken.pdf");
        File.WriteAllText(broken, "not a pdf");
        string output = System.IO.Path.Combine(_pdf.Folder, "out.pdf");
        File.WriteAllText(output, "previous");

        Assert.ThrowsAny<Exception>(() => new PdfMergeService().Merge([a, broken], output));
        Assert.Equal("previous", File.ReadAllText(output));
        Assert.Empty(Directory.GetFiles(_pdf.Folder, "*.tmp"));
    }

    [Fact]
    public void CanOpen_DetectsMissingAndWrongPasswords()
    {
        string file = _pdf.Create("locked.pdf", 1, password: "secret");

        Assert.False(PdfRenderService.CanOpen(file, null));
        Assert.False(PdfRenderService.CanOpen(file, "wrong"));
        Assert.True(PdfRenderService.CanOpen(file, "secret"));
    }

    [Fact]
    public void RenderPreview_KeepsAspectRatio_AndReportsInvalidPages()
    {
        string file = _pdf.Create("landscape.pdf", 2, size: PageSize.A4.Rotate());

        var result = PdfRenderService.RenderPreview(file, 2, 400, 400, null);
        Assert.True(result.IsValidPage);
        Assert.Equal(2, result.TotalPages);
        var image = Assert.IsType<PageImage>(result.Image);
        Assert.Equal(400, image.Width);
        Assert.InRange(image.Height, 280, 285);
        // Background is white (premultiplied BGRA) and some text pixels are dark.
        int corner = (image.Height - 2) * image.Stride + (image.Width - 2) * 4;
        Assert.Equal(new byte[] { 255, 255, 255, 255 }, image.Pixels[corner..(corner + 4)]);
        Assert.Contains(Enumerable.Range(0, image.Width * image.Height),
            i => image.Pixels[(i / image.Width) * image.Stride + (i % image.Width) * 4] < 128);

        var invalid = PdfRenderService.RenderPreview(file, 3, 400, 400, null);
        Assert.False(invalid.IsValidPage);
        Assert.Null(invalid.Image);
    }
}
