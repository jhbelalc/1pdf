using _1pdf.Localization;
using Avalonia.Controls;

namespace _1pdf.Views;

/// <summary>
/// Asks for the open password of a protected PDF. Returns the password,
/// or null when cancelled.
/// </summary>
public partial class PasswordDialog : Window
{
    public PasswordDialog() : this(string.Empty, false) { }

    public PasswordDialog(string fileName, bool previousAttemptFailed)
    {
        InitializeComponent();
        Prompt.Text = Loc.Instance.Format("PasswordPrompt", fileName);
        WrongPanel.IsVisible = previousAttemptFailed;

        OkButton.Click += (_, _) =>
        {
            if (!string.IsNullOrEmpty(PasswordBox.Text)) Close(PasswordBox.Text);
        };
        CancelButton.Click += (_, _) => Close(null);
        Opened += (_, _) => PasswordBox.Focus();
    }
}
