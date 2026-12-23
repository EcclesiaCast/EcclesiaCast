using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.VisualTree;
using EcclesiaCast.Core.Spelling;
using EcclesiaCast.Presentation.Strings;

namespace EcclesiaCast.Desktop.Controls;

/// <summary>
/// The spelling checker of a text box, <c>controls:SpellChecking.Enabled="True"</c>
/// as in WPF and on the same boxes: doubtful words are underlined in red, and a
/// right click on one offers what it may be, adding it to the church's
/// dictionary, or leaving it alone in this box. Anywhere else the box keeps the
/// menu it had. The words come from <see cref="PlatformServices.Spelling"/>;
/// without one (the tests that do not ask for it) nothing happens.
/// </summary>
public static class SpellChecking
{
    public static readonly AttachedProperty<bool> EnabledProperty =
        AvaloniaProperty.RegisterAttached<TextBox, bool>("Enabled", typeof(SpellChecking));

    private static readonly AttachedProperty<SpellingUnderline?> UnderlineProperty =
        AvaloniaProperty.RegisterAttached<TextBox, SpellingUnderline?>("Underline", typeof(SpellChecking));

    static SpellChecking() => EnabledProperty.Changed.AddClassHandler<TextBox>(OnEnabledChanged);

    public static void SetEnabled(TextBox box, bool value) => box.SetValue(EnabledProperty, value);

    public static bool GetEnabled(TextBox box) => box.GetValue(EnabledProperty);

    /// <summary>What draws the lines of a box, once it is on screen.</summary>
    internal static SpellingUnderline? UnderlineOf(TextBox box) => box.GetValue(UnderlineProperty);

    private static void OnEnabledChanged(TextBox box, AvaloniaPropertyChangedEventArgs e)
    {
        box.TemplateApplied -= OnTemplateApplied;
        box.RemoveHandler(Control.ContextRequestedEvent, OnContextRequested);
        if (e.NewValue is not true)
            return;

        box.TemplateApplied += OnTemplateApplied;
        // Before the box's own menu, which opens unless this one did.
        box.AddHandler(Control.ContextRequestedEvent, OnContextRequested, RoutingStrategies.Tunnel);
    }

    /// <summary>
    /// The lines go over the letters, inside the part that scrolls: they move
    /// and are cut off with them, and take no room.
    /// </summary>
    private static void OnTemplateApplied(object? sender, TemplateAppliedEventArgs e)
    {
        if (sender is not TextBox box
            || e.NameScope.Find<TextPresenter>("PART_TextPresenter") is not { } letters
            || letters.GetVisualParent() is not Panel panel)
            return;

        var underline = new SpellingUnderline(box, letters);
        panel.Children.Add(underline);
        box.SetValue(UnderlineProperty, underline);
    }

    // ── El menú del clic derecho ─────────────────────────────────

    private static void OnContextRequested(object? sender, ContextRequestedEventArgs e)
    {
        if (sender is not TextBox { IsReadOnly: false } box || UnderlineOf(box) is not { Checker: { } checker } underline)
            return;

        // Whatever this click opens, one still looking for its suggestions is late.
        var asked = ++underline.MenusAsked;

        // The word under the pointer; with the menu key, the one at the caret.
        var byPointer = e.TryGetPosition(underline.Letters, out var point);
        var index = byPointer ? underline.Letters.TextLayout.HitTestPoint(point).TextPosition : box.CaretIndex;
        if (underline.Marks.At(index) is not { } mark)
            return;

        e.Handled = true;
        underline.MenuOpening = OpenMenuAsync(box, underline, checker, mark, byPointer, asked);
    }

    /// <summary>
    /// Looking for the suggestions may take a tenth of a second: outside the
    /// screen's thread, where the output is also drawn.
    /// </summary>
    private static async Task OpenMenuAsync(
        TextBox box, SpellingUnderline underline, ISpellChecker checker, TextRange mark, bool byPointer, int asked)
    {
        var text = underline.Marks.Text;
        var word = text.Substring(mark.Start, mark.Length);
        var suggestions = await Task.Run(() => checker.Suggest(word));
        if (!box.IsAttachedToVisualTree() || box.Text != text || asked != underline.MenusAsked)
            return;

        var menu = new MenuFlyout();
        foreach (var suggestion in suggestions)
            Add(suggestion, () => Correct(box, underline, mark, word, suggestion)).FontWeight = FontWeight.SemiBold;
        if (suggestions.Count == 0)
            Add(Textos.Ortografia_SinSugerencias, null);

        menu.Items.Add(new Separator());
        Add(string.Format(Textos.Ortografia_Agregar, word), () => _ = Task.Run(() => checker.Add(word)));
        Add(Textos.Ortografia_Ignorar, () => underline.Ignore(word));

        menu.Items.Add(new Separator());
        Add(Textos.Texto_Cortar, box.CanCut ? box.Cut : null).InputGesture = TextBox.CutGesture;
        Add(Textos.Texto_Copiar, box.CanCopy ? box.Copy : null).InputGesture = TextBox.CopyGesture;
        Add(Textos.Texto_Pegar, box.CanPaste ? box.Paste : null).InputGesture = TextBox.PasteGesture;

        // As the box's own menu while it is open: the box then keeps its selection.
        box.ContextFlyout = menu;
        menu.Closed += (_, _) =>
        {
            if (box.ContextFlyout == menu)
                box.ClearValue(Control.ContextFlyoutProperty);
            box.Focus();
        };
        menu.ShowAt(box, showAtPointer: byPointer);

        MenuItem Add(string header, Action? action)
        {
            // In a TextBlock: a word is not read for access keys («_»).
            var item = new MenuItem { Header = new TextBlock { Text = header }, IsEnabled = action is not null };
            item.Click += (_, _) => action?.Invoke();
            menu.Items.Add(item);
            return item;
        }
    }

    /// <summary>Written as the operator would, over the word: ⌘Z brings the old one back.</summary>
    private static void Correct(TextBox box, SpellingUnderline underline, TextRange mark, string word, string suggestion)
    {
        if (box.Text is not { } text || mark.End > text.Length || text.Substring(mark.Start, mark.Length) != word)
            return;

        box.SelectionStart = mark.Start;
        box.SelectionEnd = mark.End;
        box.SelectedText = suggestion;
        underline.StopWaiting();
    }
}
