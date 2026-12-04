using _1pdf.Models;

namespace _1pdf.Tests;

public class PdfFileListTests : IDisposable
{
    private readonly TestPdf _pdf = new();

    public void Dispose() => _pdf.Dispose();

    [Fact]
    public void AddRange_SkipsNonPdf_Missing_AndCaseInsensitiveDuplicates()
    {
        string a = _pdf.Create("a.pdf", 1);
        string txt = Path.Combine(_pdf.Folder, "notes.txt");
        File.WriteAllText(txt, "x");

        var list = new PdfFileList();
        var added = list.AddRange([a, txt, a.ToUpperInvariant(), Path.Combine(_pdf.Folder, "missing.pdf")]);

        Assert.Single(added);
        Assert.Equal(1, list.Count);
    }

    [Fact]
    public void Move_ClampsAndReorders()
    {
        var list = new PdfFileList();
        list.AddRange([_pdf.Create("1.pdf", 1), _pdf.Create("2.pdf", 1), _pdf.Create("3.pdf", 1)]);

        Assert.Equal(2, list.Move(0, 99));
        Assert.EndsWith("1.pdf", list.Files[2]);
        Assert.Equal(0, list.MoveUp(1) - 0);
        Assert.Equal(0, list.MoveUp(0));
        Assert.Equal(2, list.MoveDown(2));
    }

    [Fact]
    public void BuildDefaultOutputName_UsesFirstFileFolder()
    {
        var list = new PdfFileList();
        string first = _pdf.Create("first.pdf", 1);
        list.AddRange([first]);

        Assert.Equal(Path.Combine(_pdf.Folder, "_1PDF-first.pdf"), list.BuildDefaultOutputName());
    }
}
