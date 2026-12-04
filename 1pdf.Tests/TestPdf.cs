using System.Text;
using iText.Kernel.Geom;
using iText.Kernel.Pdf;
using iText.Layout;
using iText.Layout.Element;
using Path = System.IO.Path;

namespace _1pdf.Tests;

/// <summary>
/// Creates small PDFs in a temporary folder for the tests.
/// </summary>
public sealed class TestPdf : IDisposable
{
    public string Folder { get; } = Path.Combine(Path.GetTempPath(), "1pdf-tests-" + Guid.NewGuid().ToString("N"));

    public TestPdf() => Directory.CreateDirectory(Folder);

    public string Create(string name, int pages, string? password = null, PageSize? size = null)
    {
        string path = Path.Combine(Folder, name);
        var props = new WriterProperties();
        if (password is not null)
        {
            props.SetStandardEncryption(
                Encoding.UTF8.GetBytes(password),
                Encoding.UTF8.GetBytes(password + "-owner"),
                EncryptionConstants.ALLOW_PRINTING,
                EncryptionConstants.ENCRYPTION_AES_256);
        }

        using var writer = new PdfWriter(path, props);
        using var pdf = new PdfDocument(writer);
        using var document = new Document(pdf, size ?? PageSize.A4);
        for (int i = 1; i <= pages; i++)
        {
            if (i > 1) document.Add(new AreaBreak());
            document.Add(new Paragraph($"{name} page {i}"));
        }

        return path;
    }

    public void Dispose()
    {
        try { Directory.Delete(Folder, recursive: true); } catch (IOException) { }
    }
}
