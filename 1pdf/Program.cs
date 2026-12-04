using _1pdf.Services;

namespace _1pdf;

internal static class Program
{
    /// <summary>
    ///  The main entry point for the application.
    /// </summary>
    [STAThread]
    private static void Main()
    {
        // High DPI, visual styles and text rendering come from the
        // Application* properties in 1pdf.csproj.
        ApplicationConfiguration.Initialize();

        // Any unexpected error on the UI thread is shown to the user
        // instead of silently closing the application.
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => ShowUnexpectedError(e.Exception);

        Application.Run(new Form1());
    }

    private static void ShowUnexpectedError(Exception ex)
    {
        var localization = new LocalizationService();
        MessageBox.Show(
            localization.GetString("UnexpectedError") + Environment.NewLine + ex.Message,
            localization.GetString("ErrorTitle"),
            MessageBoxButtons.OK,
            MessageBoxIcon.Error);
    }
}
