using Avalonia.Data;
using Avalonia.Markup.Xaml;

namespace _1pdf.Localization;

/// <summary>
/// XAML shorthand for a localized, live-updating string: <c>{l:Tr ChooseFiles}</c>.
/// </summary>
public sealed class TrExtension(string key) : MarkupExtension
{
    public string Key { get; set; } = key;

    public override object ProvideValue(IServiceProvider serviceProvider) =>
        new ReflectionBinding($"[{Key}]") { Source = Loc.Instance, Mode = BindingMode.OneWay };
}
