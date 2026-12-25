using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.VisualTree;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Core.Themes;
using EcclesiaCast.Desktop.Controls;
using EcclesiaCast.Desktop.Services;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;
using EcclesiaCast.ScreenSamples;
using Sample = EcclesiaCast.ScreenSamples.LibrarySamples.Sample;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>«Destacar» (batch 28z): in the song editor, in the themes and in the designer.</summary>
public sealed class EmphasisWindowTests
{
    private static T Named<T>(Window window, string name) where T : Control => window.FindControl<T>(name)!;

    /// <summary>A click of the mouse, where the control is once the window has settled.</summary>
    private static void Click(Window window, Control control)
    {
        control.BringIntoView();
        ScreenBenchTests.Settle();
        var at = control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), window)!.Value;
        window.MouseDown(at, MouseButton.Left);
        window.MouseUp(at, MouseButton.Left);
        ScreenBenchTests.Settle();
    }

    private static void Press(Window window, PhysicalKey key, RawInputModifiers modifiers)
    {
        window.KeyPressQwerty(key, modifiers);
        window.KeyReleaseQwerty(key, modifiers);
        ScreenBenchTests.Settle();
    }

    // ── The song editor ──────────────────────────────────────────

    private static (SongEditorWindow Window, TextBox Lyrics) Editor(string lyrics)
    {
        var window = new SongEditorWindow(null, LibrarySamples.Themes());
        window.Show();
        ScreenBenchTests.Settle();
        var box = Named<TextBox>(window, "LyricsBox");
        box.Text = lyrics;
        box.Focus();
        ScreenBenchTests.Settle();
        return (window, box);
    }

    private static void Select(TextBox box, int start, int end)
    {
        box.CaretIndex = end;
        box.SelectionStart = start;
        box.SelectionEnd = end;
    }

    private static string Selected(TextBox box) => box.Text![
        Math.Min(box.SelectionStart, box.SelectionEnd)..Math.Max(box.SelectionStart, box.SelectionEnd)];

    [AvaloniaFact]
    public void Ctrl_B_puts_the_asterisks_takes_them_away_and_undo_takes_it_back()
    {
        var (window, box) = Editor("Cristo vive en mí");
        Select(box, 7, 11);

        Press(window, PhysicalKey.B, RawInputModifiers.Control);
        Assert.Equal("Cristo *vive* en mí", box.Text);
        Assert.Equal("*vive*", Selected(box));

        // On what is already marked, it comes out.
        Press(window, PhysicalKey.B, RawInputModifiers.Control);
        Assert.Equal("Cristo vive en mí", box.Text);
        Assert.Equal("vive", Selected(box));

        Press(window, PhysicalKey.Z, RawInputModifiers.Control);
        Assert.Equal("Cristo *vive* en mí", box.Text);
        Press(window, PhysicalKey.Z, RawInputModifiers.Control);
        Assert.Equal("Cristo vive en mí", box.Text);
        window.Close();
    }

    [AvaloniaFact]
    public void The_button_works_with_no_selection_backwards_and_over_several_lines()
    {
        var (window, box) = Editor("Cristo vive en mí\nvive en mí");
        var button = Named<Button>(window, "EmphasisButton");

        // Nothing chosen: the word under the cursor.
        Select(box, 9, 9);
        Click(window, button);
        Assert.Equal("Cristo *vive* en mí\nvive en mí", box.Text);
        Assert.True(box.IsFocused);

        // Chosen from right to left.
        box.Text = "Cristo vive en mí\nvive en mí";
        Select(box, 17, 12);
        Click(window, button);
        Assert.Equal("Cristo vive *en mí*\nvive en mí", box.Text);

        // Several lines: each gets its own pair, and none is left open.
        box.Text = "uno dos\ntres cuatro";
        Select(box, 4, 12);
        Click(window, button);
        Assert.Equal("uno *dos*\n*tres* cuatro", box.Text);

        // With nothing to mark, nothing changes.
        box.Text = "uno  dos";
        Select(box, 3, 5);
        Click(window, button);
        Assert.Equal("uno  dos", box.Text);
        window.Close();
    }

    [AvaloniaFact]
    public void What_is_marked_is_saved_with_the_song_and_projected_in_the_second_letter()
    {
        var (window, box) = Editor("Cristo vive en mí");
        Named<TextBox>(window, "TitleBox").Text = "Vive";
        Select(box, 7, 11);
        Click(window, Named<Button>(window, "EmphasisButton"));
        window.GetVisualDescendants().OfType<Button>().Single(b => Equals(b.Content, "Guardar"))
            .RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));

        var text = window.Result!.Sections.Single().Text;
        Assert.Equal("Cristo *vive* en mí", text);
        var slide = SlideContent.FromMarked(text, theme: new SlideTheme { EmphasisFontFamily = "Arial" });
        Assert.Equal("Cristo vive en mí", slide.MainText);
        Assert.Equal("Arial", EmphasisRuns.Of(slide, slide.MainText)!.FontFamily);
    }

    [AvaloniaFact]
    public void On_a_Mac_it_is_command_B_and_the_help_says_so()
    {
        using var mac = CommandKey.Simulate(KeyModifiers.Meta);
        var (window, box) = Editor("Cristo vive");
        Select(box, 7, 11);

        Press(window, PhysicalKey.B, RawInputModifiers.Control);
        Assert.Equal("Cristo vive", box.Text);
        Press(window, PhysicalKey.B, RawInputModifiers.Meta);
        Assert.Equal("Cristo *vive*", box.Text);

        Assert.Contains("⌘B", Named<TextBlock>(window, "LyricsHelp").Text);
        Assert.Contains("⌘B", (string)ToolTip.GetTip(Named<Button>(window, "EmphasisButton"))!);
        window.Close();
    }

    // ── The themes ───────────────────────────────────────────────

    private static (ThemeManagerWindow Window, ThemeManagerViewModel Vm) Themes(
        (IThemeRepositoryLibrary Library, FakeColorPicker Colors) from)
    {
        var (themes, settings, songs) = from.Library.Parts;
        var vm = new ThemeManagerViewModel(
            themes, settings, songs, Sample.Of<IUiDispatcher>(), Sample.Of<IDialogs>(),
            Sample.Of<ITextPrompt>(), from.Colors, null);
        var window = new ThemeManagerWindow(vm, Sample.Of<IFontCatalog>(
            ("InstalledFamilies", (IReadOnlyList<string>)["Arial", "Segoe UI"])));
        window.Show();
        vm.SelectedRow = vm.Rows.Single(r => r.Theme.Name == "Azul de domingo");
        ScreenBenchTests.Settle();
        return (window, vm);
    }

    private sealed record IThemeRepositoryLibrary(
        (EcclesiaCast.Core.Abstractions.IThemeRepository, EcclesiaCast.Core.Abstractions.ISettingsStore,
            EcclesiaCast.Core.Abstractions.ISongRepository) Parts);

    [AvaloniaFact]
    public void The_theme_keeps_its_second_letter_and_color_and_shows_them_again()
    {
        var from = (new IThemeRepositoryLibrary(DesignSamples.ThemeLibrary()), new FakeColorPicker { Answer = "#FF0000" });
        var (window, vm) = Themes(from);
        var combo = Named<ComboBox>(window, "EmphasisFontCombo");
        var color = Named<TextBox>(window, "EmphasisColorBox");
        Assert.True(string.IsNullOrEmpty(combo.Text));

        combo.SelectedItem = "Arial";
        ScreenBenchTests.Settle();
        Assert.Equal("Arial", vm.EmphasisFontFamily);
        Click(window, Named<Button>(window, "EmphasisColorButton"));
        Assert.Equal("#FF0000", color.Text);
        Assert.True(vm.IsDirty);

        // «Mismo color» empties it and the chip goes back to the letter's.
        Click(window, Named<Button>(window, "SameColorButton"));
        Assert.True(string.IsNullOrEmpty(color.Text));
        Assert.Equal(vm.TextColor, vm.EmphasisColorShown);
        color.Text = "#00FF00";
        ScreenBenchTests.Settle();
        vm.SaveThemeCommand.Execute(null);
        window.Close();

        var (again, reopened) = Themes(from);
        Assert.Equal("Arial", Named<ComboBox>(again, "EmphasisFontCombo").Text);
        Assert.Equal("#00FF00", Named<TextBox>(again, "EmphasisColorBox").Text);
        Assert.False(reopened.IsDirty);

        // Another theme shows its own (none), and looking at it changes nothing.
        reopened.SelectedRow = reopened.Rows.First(r => r.Theme.Name != "Azul de domingo");
        ScreenBenchTests.Settle();
        Assert.True(string.IsNullOrEmpty(Named<ComboBox>(again, "EmphasisFontCombo").Text));
        Assert.True(string.IsNullOrEmpty(Named<TextBox>(again, "EmphasisColorBox").Text));
        Assert.False(reopened.IsDirty);

        // And picking there the one the first theme had is taken.
        Named<ComboBox>(again, "EmphasisFontCombo").SelectedItem = "Arial";
        ScreenBenchTests.Settle();
        Assert.Equal("Arial", reopened.EmphasisFontFamily);
        reopened.RevertChangesCommand.Execute(null);
        again.Close();
    }

    // ── The designer ─────────────────────────────────────────────

    private static (SongDesignerWindow Window, SongDesignerViewModel Vm, Song Song) Designer(
        Song? song = null, int slide = 0, string? themeEmphasis = null)
    {
        song ??= DesignerSamples.Song();
        var theme = DesignerSamples.SongTheme();
        theme.EmphasisFontFamily = themeEmphasis;
        var vm = new SongDesignerViewModel(song, theme, new FakeColorPicker(), SampleFonts.Two());
        var window = new SongDesignerWindow(vm, slide);
        window.Show();
        ScreenBenchTests.Settle();
        return (window, vm, song);
    }

    private static string? Chosen(SongDesignerWindow window) =>
        Named<SlideView>(window, "Preview").Slide!.Override?.EmphasisFontFamily;

    private static void Slide(SongDesignerWindow window, int index)
    {
        Named<ListBox>(window, "SlidesList").SelectedIndex = index;
        ScreenBenchTests.Settle();
    }

    [AvaloniaFact]
    public void A_slide_takes_its_own_second_letter_and_it_is_saved_and_reopened()
    {
        var (window, _, song) = Designer();
        var combo = Named<ComboBox>(window, "EmphasisFontCombo");
        Assert.True(string.IsNullOrEmpty(combo.Text));

        combo.SelectedItem = "Arial";
        ScreenBenchTests.Settle();
        Assert.Equal("Arial", Chosen(window));

        // Each slide shows its own, and the same pick works on the next one.
        Slide(window, 2);
        Assert.True(string.IsNullOrEmpty(combo.Text));
        Assert.Null(Chosen(window));
        combo.SelectedItem = "Arial";
        ScreenBenchTests.Settle();
        Assert.Equal("Arial", Chosen(window));

        Slide(window, 0);
        Assert.Equal("Arial", combo.Text);
        window.GetVisualDescendants().OfType<Button>().Single(b => Equals(b.Content, "Guardar"))
            .RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));

        Assert.Equal("Arial", song.Sections[0].GetOverride()!.EmphasisFontFamily);
        Assert.Null(song.Sections[1].GetOverride()!.EmphasisFontFamily);
        Assert.Equal("Arial", song.Sections[2].GetOverride()!.EmphasisFontFamily);

        var (again, _, _) = Designer(song);
        Assert.Equal("Arial", Named<ComboBox>(again, "EmphasisFontCombo").Text);

        // Emptied, it goes back to the theme's.
        Named<ComboBox>(again, "EmphasisFontCombo").Text = string.Empty;
        ScreenBenchTests.Settle();
        Named<TextBox>(again, "ColorBox").Focus();
        ScreenBenchTests.Settle();
        Assert.Null(Chosen(again));
        again.Close();
    }

    [AvaloniaFact]
    public void The_theme_s_letter_is_shown_and_not_copied_into_the_slide()
    {
        var (window, _, song) = Designer(themeEmphasis: "Segoe UI");
        Assert.Equal("Segoe UI", Named<ComboBox>(window, "EmphasisFontCombo").Text);

        Click(window, Named<Control>(window, "BoldToggle"));
        Assert.Null(Chosen(window));
        window.Close();
        Assert.Null(song.Sections[0].GetOverride());
    }

    [AvaloniaFact]
    public void An_extra_box_has_no_second_letter_and_leaves_the_slide_s_alone()
    {
        var (window, _, _) = Designer(slide: 1);
        var combo = Named<ComboBox>(window, "EmphasisFontCombo");
        combo.SelectedItem = "Arial";
        ScreenBenchTests.Settle();

        var picker = Named<ComboBox>(window, "BoxPicker");
        picker.SelectedIndex = 1;
        ScreenBenchTests.Settle();
        Assert.False(combo.IsEffectivelyEnabled);
        Click(window, Named<Control>(window, "BoldToggle"));
        Assert.Equal("Arial", Chosen(window));

        picker.SelectedIndex = 0;
        ScreenBenchTests.Settle();
        Assert.True(combo.IsEffectivelyEnabled);
        Assert.Equal("Arial", combo.Text);
        window.Close();
    }

    [AvaloniaFact]
    public void A_letter_written_and_not_confirmed_stays_with_its_slide_and_escape_saves_nothing()
    {
        var (window, _, song) = Designer(slide: 1);
        var combo = Named<ComboBox>(window, "EmphasisFontCombo");
        combo.Text = "Arial";

        // Choosing the extra box with the keyboard takes it for the box being left.
        Named<ComboBox>(window, "BoxPicker").SelectedIndex = 1;
        ScreenBenchTests.Settle();
        Assert.Equal("Arial", Chosen(window));

        Named<ComboBox>(window, "BoxPicker").SelectedIndex = 0;
        ScreenBenchTests.Settle();
        Slide(window, 0);
        Assert.Null(Chosen(window));
        window.Close();
        Assert.Null(song.Sections[1].GetOverride()!.EmphasisFontFamily);
    }
}
