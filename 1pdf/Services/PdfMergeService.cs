using System.Text;
using iText.Kernel.Pdf;
using iText.Kernel.Utils;
using iTextPdfDocument = iText.Kernel.Pdf.PdfDocument;

namespace _1pdf.Services;

/// <summary>
/// Handles PDF merging operations using iText.
/// No UI dependencies — fully testable in isolation.
/// </summary>
public class PdfMergeService
{
    /// <summary>
    /// Merges multiple PDF files into a single output file.
    /// The result is written to a temporary file first and moved into
    /// place only when the merge succeeds, so a failure never leaves a
    /// half-written PDF behind nor destroys an existing file.
    /// </summary>
    /// <param name="inputFiles">Ordered list of source PDF paths.</param>
    /// <param name="outputFile">Destination path for the merged PDF.</param>
    /// <param name="passwordLookup">
    /// Optional lookup returning the password for a given input file,
    /// or null when the file is not protected.
    /// </param>
    public void Merge(IReadOnlyList<string> inputFiles, string outputFile,
        Func<string, string?>? passwordLookup = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(inputFiles);
        ArgumentException.ThrowIfNullOrWhiteSpace(outputFile);

        string fullOutput = Path.GetFullPath(outputFile);
        if (inputFiles.Any(f => IsSamePath(f, fullOutput)))
        {
            throw new InvalidOperationException("The output file cannot be one of the input files.");
        }

        string tempFile = fullOutput + ".1pdf.tmp";
        try
        {
            var writerProperties = new WriterProperties().SetFullCompressionMode(true);
            using (var writer = new PdfWriter(tempFile, writerProperties))
            using (var document = new iTextPdfDocument(writer))
            {
                var merger = new PdfMerger(document);

                foreach (var inputFile in inputFiles)
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    var readerProperties = new ReaderProperties();
                    string? password = passwordLookup?.Invoke(inputFile);
                    if (!string.IsNullOrEmpty(password))
                    {
                        readerProperties.SetPassword(Encoding.UTF8.GetBytes(password));
                    }

                    using var reader = new PdfReader(inputFile, readerProperties);
                    // A user (open) password grants read access but iText
                    // refuses to copy pages without the owner password
                    // unless this is set. The user already unlocked the
                    // file, so merging their own document is legitimate.
                    reader.SetUnethicalReading(true);

                    using var sourceDocument = new iTextPdfDocument(reader);
                    merger.Merge(sourceDocument, 1, sourceDocument.GetNumberOfPages());
                }
            }

            File.Move(tempFile, fullOutput, overwrite: true);
        }
        finally
        {
            if (File.Exists(tempFile))
            {
                try { File.Delete(tempFile); } catch (IOException) { /* best effort */ }
            }
        }
    }

    /// <summary>
    /// Runs <see cref="Merge"/> on a background thread.
    /// </summary>
    public Task MergeAsync(IReadOnlyList<string> inputFiles, string outputFile,
        Func<string, string?>? passwordLookup = null,
        CancellationToken cancellationToken = default) =>
        Task.Run(() => Merge(inputFiles, outputFile, passwordLookup, cancellationToken), cancellationToken);

    /// <summary>
    /// True when both paths point to the same file (case-insensitive, as on Windows).
    /// </summary>
    public static bool IsSamePath(string a, string b) =>
        string.Equals(Path.GetFullPath(a), Path.GetFullPath(b), StringComparison.OrdinalIgnoreCase);
}
