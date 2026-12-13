using Avalonia.Markup.Xaml;
using EcclesiaCast.Desktop.Services;
using EcclesiaCast.Presentation.Strings;

namespace EcclesiaCast.Desktop.Texts;

/// <summary>
/// A text of the program by its key: <c>{t:T Ajustes.General}</c>, with
/// <c>xmlns:t="using:EcclesiaCast.Desktop.Texts"</c>. It is read in the
/// program's language (Presentation/Strings/Textos*.resx) and, as
/// <c>{controls:Keys …}</c> does, the keys it names are written as this
/// keyboard says them (Ctrl+K on Windows, ⌘K on a Mac): a text with keys in it
/// needs nothing more.
/// </summary>
public sealed class TExtension(string key) : MarkupExtension
{
    public string Key { get; } = key;

    public override object ProvideValue(IServiceProvider serviceProvider) => CommandKey.Text(TextLookup.Get(Key));
}
