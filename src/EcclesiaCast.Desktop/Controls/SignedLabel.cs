using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace EcclesiaCast.Desktop.Controls;

/// <summary>
/// A text the view model gives with a sign in front («🎨 Tema principal»),
/// with the sign drawn in the ink of the text, as WPF shows it: written, the
/// Mac would paint it as a coloured emoji (docs/guia-wpf-a-avalonia.md,
/// «Íconos sin color»). A text without one of those signs shows as it is.
/// </summary>
public sealed class SignedLabel : DockPanel
{
    private static readonly (string Sign, string Drawing)[] Signs =
    [
        ("🖼", "PictureSign"),
        ("🎞", "FilmSign"),
        ("🎨", "PaletteSign"),
        ("📑", "PresentationSign"),
        ("🔇", "MutedSign"),
        ("🔊", "SpeakerSign"),
    ];

    /// <summary>True when the text starts with one of the signs this draws.</summary>
    public static bool HasSign(string? text) =>
        text is not null && Signs.Any(s => text.StartsWith(s.Sign, StringComparison.Ordinal));

    public static readonly StyledProperty<string?> TextProperty =
        AvaloniaProperty.Register<SignedLabel, string?>(nameof(Text));

    private readonly PathIcon _sign = new()
    {
        Width = 12,
        Height = 11,
        Margin = new Thickness(0, 0, 5, 0),
        VerticalAlignment = VerticalAlignment.Center,
        IsVisible = false,
    };

    private readonly TextBlock _words = new()
    {
        TextTrimming = TextTrimming.CharacterEllipsis,
        VerticalAlignment = VerticalAlignment.Center,
    };

    public SignedLabel()
    {
        SetDock(_sign, Dock.Left);
        Children.Add(_sign);
        Children.Add(_words);
    }

    public string? Text { get => GetValue(TextProperty); set => SetValue(TextProperty, value); }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == TextProperty)
            Show();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        Show();
    }

    private void Show()
    {
        var text = Text ?? string.Empty;
        string? drawing = null;
        foreach (var (sign, name) in Signs)
        {
            if (!text.StartsWith(sign, StringComparison.Ordinal))
                continue;

            drawing = name;
            text = text[sign.Length..].TrimStart();
            break;
        }

        _words.Text = text;
        _sign.IsVisible = drawing is not null;
        if (drawing is not null && this.TryFindResource(drawing, out var found) && found is Geometry data)
            _sign.Data = data;
    }
}
