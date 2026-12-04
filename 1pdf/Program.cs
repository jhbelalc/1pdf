using Avalonia;

namespace _1pdf;

internal static class Program
{
    /// <summary>
    /// Files passed on the command line (e.g. "Open with 1PDF").
    /// </summary>
    public static string[] StartupFiles { get; private set; } = [];

    [STAThread]
    public static void Main(string[] args)
    {
        StartupFiles = args;
        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    // Also used by the XAML previewer.
    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .WithInterFont()
            .LogToTrace();
}
