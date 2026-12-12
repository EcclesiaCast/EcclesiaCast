using Avalonia.Markup.Xaml;
using EcclesiaCast.Desktop.Services;

namespace EcclesiaCast.Desktop.Controls;

/// <summary>
/// A text that names keys: <c>{controls:Keys 'Ctrl+K busca en todo'}</c>. What
/// is written is the text of the WPF window, letter by letter (the content
/// tests compare it with WPF); on a Mac the screen shows it as that keyboard
/// says it (⌘K busca en todo), and on Windows it is the same text.
/// </summary>
public sealed class KeysExtension(string windowsText) : MarkupExtension
{
    public string WindowsText { get; } = windowsText;

    public override object ProvideValue(IServiceProvider serviceProvider) => CommandKey.Text(WindowsText);
}
