using System.ComponentModel;
using System.Globalization;
using System.Resources;

namespace _1pdf.Localization;

/// <summary>
/// Localized strings with live language switching: XAML binds to the
/// indexer (see <see cref="TrExtension"/>), and changing the culture
/// refreshes every bound text at once.
/// </summary>
public sealed class Loc : INotifyPropertyChanged
{
    public static readonly string[] SupportedCultures = ["en", "es"];

    private readonly ResourceManager _resources = new("_1pdf.Resources.Strings", typeof(Loc).Assembly);

    public static Loc Instance { get; } = new();

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>
    /// Raised after the language changes, for texts built in code.
    /// </summary>
    public event EventHandler? CultureChanged;

    public CultureInfo Culture { get; private set; } = CultureInfo.CurrentUICulture;

    public string this[string key] => _resources.GetString(key, Culture) ?? key;

    public string Format(string key, params object?[] args) =>
        string.Format(Culture, this[key], args);

    /// <summary>
    /// The operating system language when it is supported, English otherwise.
    /// </summary>
    public static string DefaultCultureName()
    {
        string os = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
        return SupportedCultures.Contains(os) ? os : "en";
    }

    public void SetCulture(string name)
    {
        var culture = CultureInfo.GetCultureInfo(name);
        Culture = culture;
        CultureInfo.CurrentUICulture = culture;
        CultureInfo.CurrentCulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;
        CultureInfo.DefaultThreadCurrentCulture = culture;

        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Item[]"));
        CultureChanged?.Invoke(this, EventArgs.Empty);
    }
}
