using System.Reflection;
using _1pdf.Localization;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace _1pdf.Views;

public partial class AboutWindow : Window
{
    public AboutWindow()
    {
        InitializeComponent();
        var version = Assembly.GetExecutingAssembly().GetName().Version ?? new Version(0, 0);
        VersionText.Text = Loc.Instance.Format("AboutVersion", version.ToString(3));
    }

    private void OnClose(object? sender, RoutedEventArgs e) => Close();
}
