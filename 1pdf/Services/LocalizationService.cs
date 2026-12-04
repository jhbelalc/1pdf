using System.Globalization;
using System.Reflection;
using System.Resources;

namespace _1pdf.Services;

/// <summary>
/// Manages application culture and localized string retrieval.
/// Wraps ResourceManager so forms never touch resources directly.
/// </summary>
public class LocalizationService
{
    private readonly ResourceManager _resourceManager =
        new("_1pdf.Properties.Resources", Assembly.GetExecutingAssembly());

    /// <summary>
    /// The culture currently applied to the UI thread.
    /// </summary>
    public CultureInfo CurrentCulture => CultureInfo.CurrentUICulture;

    /// <summary>
    /// True when the current UI culture is Spanish.
    /// </summary>
    public bool IsSpanish =>
        CurrentCulture.TwoLetterISOLanguageName.Equals("es", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Applies the given culture to the current thread and to any
    /// thread started afterwards (e.g. background render tasks).
    /// </summary>
    /// <param name="cultureName">Culture name, e.g. "en-US" or "es-ES".</param>
    public void SetCulture(string cultureName)
    {
        var culture = CultureInfo.GetCultureInfo(cultureName);
        CultureInfo.CurrentUICulture = culture;
        CultureInfo.CurrentCulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;
        CultureInfo.DefaultThreadCurrentCulture = culture;
    }

    /// <summary>
    /// Gets a localized string for the current culture, or the key itself when missing.
    /// </summary>
    public string GetString(string key) =>
        _resourceManager.GetString(key, CurrentCulture) ?? key;

    /// <summary>
    /// Gets a localized string formatted with the provided arguments.
    /// </summary>
    public string GetString(string key, params object?[] args) =>
        string.Format(CurrentCulture, GetString(key), args);

    /// <summary>
    /// Gets an image resource by key, or null when not found.
    /// </summary>
    public Image? GetImage(string key) =>
        _resourceManager.GetObject(key, CurrentCulture) as Image;
}
