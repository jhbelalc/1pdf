namespace _1pdf.Services;

/// <summary>
/// The window-side operations the view model needs (pickers and dialogs),
/// kept behind an interface so the view model stays free of UI types.
/// </summary>
public interface IDialogService
{
    /// <summary>Screen pixels per device-independent pixel, for crisp renders.</summary>
    double RenderScaling { get; }

    Task<IReadOnlyList<string>> PickPdfFilesAsync();

    Task<string?> PickFolderAsync(string? startFolder);

    /// <summary>
    /// Asks for a password; returns null when the user cancels.
    /// </summary>
    Task<string?> AskPasswordAsync(string fileName, bool previousAttemptFailed);

    Task<bool> ConfirmAsync(string title, string message, string confirmText);

    Task ShowAboutAsync();
}
