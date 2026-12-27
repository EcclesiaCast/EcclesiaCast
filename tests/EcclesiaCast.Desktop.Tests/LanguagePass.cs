using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.VisualTree;
using EcclesiaCast.Desktop.Controls;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>
/// One drawing of a screen in one language, for <see cref="ClippingTests"/>:
/// while it lasts, the screens bench leaves its pictures in
/// artifacts/idiomas/&lt;language&gt;/ and every picture is looked over for texts
/// that are cut, covered or out of their place.
/// </summary>
internal sealed class LanguagePass : IDisposable
{
    private static bool _watching;

    private readonly LanguageSettingsTests.InLanguage _language;
    private readonly List<Window> _windows = [];

    public static LanguagePass? Current { get; private set; }

    public LanguagePass(string language)
    {
        if (!_watching)
        {
            _watching = true;
            Window.WindowOpenedEvent.AddClassHandler<Window>((window, _) => Current?._windows.Add(window));
        }

        Language = language;
        _language = new LanguageSettingsTests.InLanguage(language);
        Current = this;
    }

    public string Language { get; }

    /// <summary>The part of the window the next picture shows, when it is not the whole.</summary>
    public Control? Part { get; set; }

    /// <summary>What is wrong, by the place of the text in the screen (the same in every language).</summary>
    public Dictionary<string, string> Problems { get; } = [];

    /// <summary>Every text seen, by its place.</summary>
    public Dictionary<string, string> Texts { get; } = [];

    public PixelSize Look(Bitmap picture, string name)
    {
        var folder = Path.Combine(ClippingTests.Folder, Language);
        Directory.CreateDirectory(folder);
        picture.Save(Path.Combine(folder, name + ".png"), PngBitmapEncoderOptions.Default);
        var size = picture.PixelSize;
        picture.Dispose();

        var roots = Part is { } part ? [part] : _windows.Where(w => w.IsVisible).Cast<Control>().ToList();
        Part = null;
        foreach (var root in roots)
            Check(root);
        return size;
    }

    private void Check(Control root)
    {
        var top = (Visual?)TopLevel.GetTopLevel(root) ?? root;
        var shown = new List<(string Place, string Text, Rect Area, TextBlock Block)>();

        foreach (var block in root.GetVisualDescendants().Prepend(root).OfType<TextBlock>())
        {
            var text = (block.Inlines is { Count: > 0 } inlines ? inlines.Text : block.Text)?.Trim();
            if (string.IsNullOrEmpty(text) || !text.Any(char.IsLetter) || !Seen(block))
                continue;

            var place = Place(block);
            Texts[place] = text;

            // Cut on purpose, with its «…».
            var trimmed = block.TextTrimming != TextTrimming.None;
            var need = new Size(block.TextLayout.Width, block.TextLayout.Height);
            var room = block.Bounds.Size.Deflate(block.Padding);
            if (!trimmed && (need.Width > room.Width + 1.5 || need.Height > room.Height + 1.5))
                Problems[place] = $"cortado: «{text}» necesita {need.Width:0}×{need.Height:0} y tiene {room.Width:0}×{room.Height:0}";

            var at = 0;
            foreach (var line in block.TextLayout.TextLines.SkipLast(1))
            {
                at += line.Length;
                if (at > 0 && at < text.Length && char.IsLetter(text[at - 1]) && char.IsLetter(text[at]))
                    Problems[place] = $"palabra partida: «{text}»";
            }

            if (block.TransformToVisual(top) is not { } transform)
                continue;
            var area = new Rect(block.Padding.Left, block.Padding.Top,
                Math.Min(need.Width, room.Width), Math.Min(need.Height, room.Height));
            if (block.TextAlignment == TextAlignment.Center)
                area = area.WithX(area.X + Math.Max(0, (room.Width - need.Width) / 2));
            else if (block.TextAlignment == TextAlignment.Right)
                area = area.WithX(area.X + Math.Max(0, room.Width - need.Width));
            area = area.TransformToAABB(transform);

            var visible = area;
            foreach (var parent in block.GetVisualAncestors().OfType<Visual>())
            {
                if (parent is Canvas)
                    break;
                if (parent.TransformToVisual(top) is not { } up)
                    break;
                var bounds = new Rect(parent.Bounds.Size).TransformToAABB(up);
                if (parent is ScrollContentPresenter scroll)
                {
                    // What is scrolled away is not cut; what cannot be scrolled sideways is.
                    if (!scroll.CanHorizontallyScroll && (area.Left < bounds.Left - 2 || area.Right > bounds.Right + 2))
                        Problems.TryAdd(place, $"se sale de costado: «{text}»");
                    visible = visible.Intersect(bounds);
                    break;
                }

                if (!trimmed && (area.Left < bounds.Left - 2 || area.Right > bounds.Right + 2
                    || area.Top < bounds.Top - 3 || area.Bottom > bounds.Bottom + 3))
                {
                    Problems.TryAdd(place, $"fuera de su lugar: «{text}» se sale de {parent.GetType().Name}");
                    break;
                }
            }

            if (visible.Width > 0 && visible.Height > 0)
                shown.Add((place, text, visible, block));
        }

        for (var i = 0; i < shown.Count; i++)
        {
            for (var j = i + 1; j < shown.Count; j++)
            {
                var common = shown[i].Area.Intersect(shown[j].Area);
                if (common.Width > 3 && common.Height > 3)
                    Problems.TryAdd(shown[j].Place, $"encimado: «{shown[j].Text}» con «{shown[i].Text}»");
            }
        }
    }

    /// <summary>On screen, and not part of a drawing of what is projected.</summary>
    private static bool Seen(TextBlock block) =>
        block.IsEffectivelyVisible
        && !block.GetVisualAncestors().Prepend(block).Any(v =>
            v.Opacity < 0.05 || v is SlideView or StageView or Viewbox);

    private static string Place(Visual visual)
    {
        var steps = visual.GetVisualAncestors().Prepend(visual)
            .Select(v => v.GetType().Name + "#" + (v.GetVisualParent() is { } p ? p.GetVisualChildren().ToList().IndexOf(v) : 0));
        return string.Join("/", steps.Reverse());
    }

    public void Dispose()
    {
        Current = null;
        foreach (var window in _windows.Where(w => w.IsVisible).ToList())
            window.Close();
        _language.Dispose();
    }
}
