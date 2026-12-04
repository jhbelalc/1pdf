using System.Diagnostics;
using System.Globalization;

namespace _1pdf.Services;

/// <summary>
/// Opens files and folders with the operating system's own tools.
/// </summary>
public static class Shell
{
    public static void Open(string path) =>
        Process.Start(new ProcessStartInfo(path) { UseShellExecute = true })?.Dispose();

    /// <summary>
    /// Shows the file selected in the system file manager when possible,
    /// or opens its folder otherwise.
    /// </summary>
    public static void Reveal(string filePath)
    {
        if (OperatingSystem.IsWindows())
        {
            Process.Start("explorer.exe", $"/select,\"{filePath}\"")?.Dispose();
        }
        else if (OperatingSystem.IsMacOS())
        {
            Process.Start("open", ["-R", filePath])?.Dispose();
        }
        else
        {
            Process.Start("xdg-open", [Path.GetDirectoryName(filePath) ?? filePath])?.Dispose();
        }
    }

    /// <summary>
    /// Human friendly file size, e.g. "2.1 MB".
    /// </summary>
    public static string FormatSize(long bytes, CultureInfo culture)
    {
        string[] units = ["B", "KB", "MB", "GB"];
        double size = bytes;
        int unit = 0;
        while (size >= 1024 && unit < units.Length - 1)
        {
            size /= 1024;
            unit++;
        }

        return unit == 0
            ? $"{bytes} B"
            : string.Format(culture, "{0:0.#} {1}", size, units[unit]);
    }
}
