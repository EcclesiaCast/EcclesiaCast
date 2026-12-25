using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Desktop.Controls;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>
/// Texto rápido, Aviso al pie, Resaltar and Notas (batch 21c), with real keys,
/// and highlighting by pointing at the words on the Live preview.
/// </summary>
public sealed partial class MainWindowTests
{
    private static T InTool<T>(OpenWindow open, string body, string name) where T : Control =>
        open.Named<UserControl>(body).FindControl<T>(name)
        ?? throw new InvalidOperationException(name + " is not in " + body);

    private static void ChooseTool(OpenWindow open, string tab)
    {
        // A window just resized takes two passes to put the tabs in their place, and a click that
        // misses the tab leaves a test looking at nothing (review of batch 28y).
        ScreenBenchTests.Settle();
        Click(open, open.Named<RadioButton>(tab));
        Dispatcher.UIThread.RunJobs();
        Assert.True(open.Named<RadioButton>(tab).IsChecked, $"El clic no llegó a la pestaña {tab}");
    }

    /// <summary>A box with the keyboard, as after clicking in it.</summary>
    private static TextBox Focused(TextBox box)
    {
        Assert.True(box.Focus());
        Dispatcher.UIThread.RunJobs();
        return box;
    }

    /// <summary>
    /// The key of Ctrl+Enter in these boxes: their bindings are written per
    /// system (OnPlatform), so on a real Mac it is ⌘ even in the tests.
    /// </summary>
    private static RawInputModifiers SystemCommand =>
        OperatingSystem.IsMacOS() ? RawInputModifiers.Meta : RawInputModifiers.Control;

    private static void Type(OpenWindow open, string words)
    {
        open.Window.KeyTextInput(words);
        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaFact]
    public void Each_tool_tab_shows_its_own_body()
    {
        using var open = new OpenWindow();
        (string Tab, string Body)[] tools =
        [
            ("TabQuick", "QuickTextBody"), ("TabOverlay", "OverlayBody"), ("TabHighlight", "HighlightBody"),
            ("TabNotes", "NotesBody"), ("TabMusic", "MusicBody"),
        ];

        foreach (var (tab, body) in tools)
        {
            ChooseTool(open, tab);
            Assert.All(tools, t => Assert.Equal(t.Body == body, open.Named<UserControl>(t.Body).IsVisible));
        }
    }

    [AvaloniaFact]
    public void In_the_quick_text_Enter_makes_a_line_and_Ctrl_Enter_projects()
    {
        using var open = new OpenWindow();
        open.Vm.QuickText = string.Empty;
        var box = Focused(InTool<TextBox>(open, "QuickTextBody", "QuickTextBox"));

        Type(open, "Reunión");
        Press(open, PhysicalKey.Enter);
        Type(open, "a las 20");

        Assert.Equal("Reunión" + Environment.NewLine + "a las 20", open.Vm.QuickText);
        Assert.DoesNotContain("Reunión", open.Vm.Projection.Slide?.MainText ?? string.Empty);

        Press(open, PhysicalKey.Enter, SystemCommand);

        Assert.StartsWith("Reunión", open.Vm.Projection.Slide!.MainText);
        Assert.Equal("Reunión" + Environment.NewLine + "a las 20", box.Text);
    }

    [AvaloniaFact]
    public void The_typeface_boxes_show_what_is_chosen_and_take_what_is_typed()
    {
        using var open = new OpenWindow();
        ChooseTool(open, "TabQuick");
        var font = InTool<ComboBox>(open, "QuickTextBody", "QuickTextFontBox");
        Assert.Same(open.Vm.SystemFonts, font.ItemsSource);

        open.Vm.QuickTextFont = "Arial";
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("Arial", font.Text);

        var inside = Focused(font.GetVisualDescendants().OfType<TextBox>().Single());
        inside.SelectAll();
        Type(open, "Verdana");
        Assert.Equal("Verdana", open.Vm.QuickTextFont);

        ChooseTool(open, "TabOverlay");
        var overlayFont = InTool<ComboBox>(open, "OverlayBody", "OverlayFontBox");
        Focused(overlayFont.GetVisualDescendants().OfType<TextBox>().Single());
        Type(open, "Georgia");
        Assert.Equal("Georgia", open.Vm.OverlayFont);
        Assert.Equal("Georgia", open.Vm.Projection.OverlayFontFamily);
    }

    [AvaloniaFact]
    public void The_foot_notice_goes_on_with_Ctrl_Enter_and_its_button_stays_lit()
    {
        using var open = new OpenWindow();
        ChooseTool(open, "TabOverlay");
        var show = InTool<Button>(open, "OverlayBody", "OverlayShowButton");
        open.Vm.OverlayText = string.Empty;
        Assert.DoesNotContain("lit", show.Classes);

        Focused(InTool<TextBox>(open, "OverlayBody", "OverlayTextBox"));
        Type(open, "Luces prendidas");
        Press(open, PhysicalKey.Enter, SystemCommand);

        Assert.True(open.Vm.IsOverlayActive);
        Assert.Equal("Luces prendidas", open.Vm.Projection.Overlay);
        Assert.Contains("lit", show.Classes);
        Assert.Equal(new Thickness(0), show.BorderThickness);

        open.Vm.HideOverlayCommand.Execute(null);
        Dispatcher.UIThread.RunJobs();
        Assert.DoesNotContain("lit", show.Classes);
    }

    [AvaloniaFact]
    public void The_stage_notes_go_with_Ctrl_Enter_and_their_button_stays_lit()
    {
        using var open = new OpenWindow();
        ChooseTool(open, "TabNotes");
        var show = InTool<Button>(open, "NotesBody", "StageNotesShowButton");
        open.Vm.StageNotesText = string.Empty;

        Focused(InTool<TextBox>(open, "NotesBody", "StageNotesBox"));
        Type(open, "El coro dos veces");
        Press(open, PhysicalKey.Enter, SystemCommand);

        Assert.True(open.Vm.IsStageNotesActive);
        Assert.Contains("lit", show.Classes);
    }

    [AvaloniaFact]
    public void What_is_typed_in_Resaltar_is_painted_at_once_and_the_button_takes_it_off()
    {
        using var open = new OpenWindow();
        ChooseTool(open, "TabHighlight");

        Focused(InTool<TextBox>(open, "HighlightBody", "HighlightBox"));
        Type(open, "Dios; cielos");

        Assert.Equal(["Dios", "cielos"], open.Vm.Projection.Highlight.Terms);

        Click(open, InTool<Button>(open, "HighlightBody", "HighlightClearButton"));
        Assert.True(open.Vm.Projection.Highlight.IsEmpty);
        Assert.Equal(string.Empty, InTool<TextBox>(open, "HighlightBody", "HighlightBox").Text ?? string.Empty);
    }

    // ── Señalar sobre el LIVE ────────────────────────────────────

    private static string LiveText(OpenWindow open) => open.Vm.Projection.Slide!.MainText!;

    /// <summary>Where on the window the middle of a letter of the Live preview is.</summary>
    private static Point OnLive(OpenWindow open, int letter)
    {
        var text = open.Named<ProjectedView>("LiveView").SlideView.FindControl<TextBlock>("MainText")!;
        var box = text.TextLayout.HitTestTextPosition(letter);
        var inside = new Point(box.X + (box.Width * 0.25), box.Y + (box.Height / 2));
        return text.TranslatePoint(inside, open.Window)!.Value;
    }

    private static Point OnWord(OpenWindow open, string word) =>
        OnLive(open, LiveText(open).IndexOf(word, StringComparison.CurrentCultureIgnoreCase) + 1);

    private static void Sweep(OpenWindow open, Point from, Point to, RawInputModifiers keys = RawInputModifiers.None)
    {
        open.Window.MouseDown(from, MouseButton.Left, keys);
        open.Window.MouseMove(to, keys | RawInputModifiers.LeftMouseButton);
        open.Window.MouseUp(to, MouseButton.Left, keys);
        Dispatcher.UIThread.RunJobs();
    }

    private static List<string> MarkedOnLive(OpenWindow open) =>
        open.Vm.Projection.Highlight.Spans.Select(s => LiveText(open).Substring(s.Start, s.Length)).ToList();

    [AvaloniaFact]
    public void A_click_on_the_Live_marks_the_word_Shift_adds_and_a_second_click_takes_it_off()
    {
        using var open = new OpenWindow();

        var first = OnWord(open, "contemplar");
        Sweep(open, first, first);
        Assert.Equal(["contemplar"], MarkedOnLive(open));

        var second = OnWord(open, "estrellas");
        Sweep(open, second, second, RawInputModifiers.Shift);
        Assert.Equal(["contemplar", "estrellas"], MarkedOnLive(open));

        Sweep(open, OnWord(open, "contemplar"), OnWord(open, "contemplar"));
        Assert.Equal(["estrellas"], MarkedOnLive(open));

        // Without Shift, a new mark takes the place of the others.
        Sweep(open, OnWord(open, "firmamento"), OnWord(open, "firmamento"));
        Assert.Equal(["firmamento"], MarkedOnLive(open));
    }

    [AvaloniaFact]
    public void A_drag_on_the_Live_shows_the_selection_and_marks_the_phrase_on_release()
    {
        using var open = new OpenWindow();
        var from = OnWord(open, "firmamento");
        var to = OnWord(open, "estrellas");
        var main = open.Named<ProjectedView>("LiveView").SlideView.FindControl<TextBlock>("MainText")!;

        open.Window.MouseDown(from, MouseButton.Left);
        open.Window.MouseMove(to, RawInputModifiers.LeftMouseButton);
        Dispatcher.UIThread.RunJobs();

        var selected = main.Inlines!.OfType<Avalonia.Controls.Documents.Run>()
            .Single(r => r.Background is ISolidColorBrush { Color: { A: 0xB0, R: 0x2F, G: 0x63, B: 0xC9 } });
        Assert.Equal("firmamento y las estrellas", selected.Text);
        // The screen waits for the release.
        Assert.True(open.Vm.Projection.Highlight.IsEmpty);

        open.Window.MouseUp(to, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(["firmamento y las estrellas"], MarkedOnLive(open));
        Assert.DoesNotContain(main.Inlines!.OfType<Avalonia.Controls.Documents.Run>(),
            r => r.Background is ISolidColorBrush { Color.A: 0xB0 });
    }

    [AvaloniaFact]
    public void A_click_beside_the_words_of_the_Live_marks_nothing()
    {
        using var open = new OpenWindow();
        var frame = open.Named<Border>("LiveFrame");
        var corner = frame.TranslatePoint(new Point(3, 3), open.Window)!.Value;

        Sweep(open, corner, corner);

        Assert.True(open.Vm.Projection.Highlight.IsEmpty);
    }

    [AvaloniaFact]
    public void A_typed_phrase_is_painted_even_where_the_line_of_the_slide_wraps()
    {
        // Centred, the Avalonia slide breaks a wrapped line by hand: the typed
        // words are still looked for in the text as written, as in WPF.
        var view = new SlideView
        {
            Width = 1920,
            Height = 1080,
            Slide = new SlideContent(
                "Porque de tal manera amó Dios al mundo que ha dado a su Hijo unigénito para que todo aquel que en él cree no se pierda",
                Theme: Core.Themes.SlideTheme.Fallback),
        };
        var window = new Window { Width = 1920, Height = 1080, Content = view };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        var main = view.FindControl<TextBlock>("MainText")!;
        var drawn = main.Text!;
        var wrap = drawn.IndexOf('\n');
        Assert.True(wrap > 0, "the sample text must wrap");
        var before = drawn.LastIndexOf(' ', wrap - 1) + 1;
        var after = drawn.IndexOf(' ', wrap + 1);
        var phrase = drawn[before..after].Replace('\n', ' ');

        view.Highlight = new HighlightSet([phrase], []);
        Dispatcher.UIThread.RunJobs();

        var marked = main.Inlines!.OfType<Avalonia.Controls.Documents.Run>().Single(r => r.Background is not null);
        Assert.Equal(phrase, marked.Text!.Replace('\n', ' '));
        window.Close();
    }
}
