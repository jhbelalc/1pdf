using Avalonia.Controls;

namespace _1pdf.Views;

/// <summary>
/// Yes/no question; returns true only when the user confirms.
/// Cancel is the default so Enter never destroys anything by accident.
/// </summary>
public partial class ConfirmDialog : Window
{
    public ConfirmDialog() : this(string.Empty, string.Empty, string.Empty) { }

    public ConfirmDialog(string title, string message, string confirmText)
    {
        InitializeComponent();
        Title = title;
        Heading.Text = title;
        Message.Text = message;
        ConfirmButton.Content = confirmText;
        ConfirmButton.Click += (_, _) => Close(true);
        CancelButton.Click += (_, _) => Close(false);
    }
}
