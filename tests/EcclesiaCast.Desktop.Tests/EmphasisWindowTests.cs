using EcclesiaCast.Presentation.Strings;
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

    /// <summary>Review of batch 28z: on something already marked, on the section lines and on several lines, and back with Ctrl+Z.</summary>
    [AvaloniaFact]
    public void It_leaves_no_loose_asterisk_nor_touches_the_section_lines()
    {
        var (window, box) = Editor("*Santo es* el Señor");
        Select(box, 1, 6);
        Press(window, PhysicalKey.B, RawInputModifiers.Control);
        Assert.Equal("Santo es el Señor", box.Text);
        Assert.Equal("Santo es", Selected(box));

        const string song = "[Coro]\nCristo vive\nen mí";
        box.Text = song;
        Select(box, 0, song.Length);
        Press(window, PhysicalKey.B, RawInputModifiers.Control);
        Assert.Equal("[Coro]\n*Cristo vive*\n*en mí*", box.Text);
        Press(window, PhysicalKey.B, RawInputModifiers.Control);
        Assert.Equal(song, box.Text);
        Press(window, PhysicalKey.Z, RawInputModifiers.Control);
        Assert.Equal("[Coro]\n*Cristo vive*\n*en mí*", box.Text);
        Press(window, PhysicalKey.Z, RawInputModifiers.Control);
        Assert.Equal(song, box.Text);
        Assert.True(box.IsFocused);
        window.Close();
    }

    /// <summary>Review of batch 28z: the row of buttons in the narrowest window, in every language.</summary>
    [AvaloniaTheory]
    [InlineData("es")]
    [InlineData("en")]
    [InlineData("it")]
    [InlineData("pt-BR")]
    [InlineData("qps-ploc")]
    public void In_the_smallest_editor_no_button_covers_another_nor_the_lyrics(string language)
    {
        using var _ = new LanguageSettingsTests.InLanguage(language);
        var (window, box) = Editor("Cristo vive");
        (window.Width, window.Height) = (window.MinWidth, window.MinHeight);
        ScreenBenchTests.Settle();
        ScreenBenchTests.Settle();

        Rect Place(Control control) => new(control.TranslatePoint(default, window)!.Value, control.Bounds.Size);
        var row = window.GetVisualDescendants().OfType<Button>().Where(b => b.Classes.Contains("tag")).Select(Place).ToList();
        Assert.Equal(5, row.Count);
        var others = row.Append(Place(box)).Append(Place(Named<TextBlock>(window, "LyricsHelp"))).ToList();
        foreach (var button in row)
        {
            Assert.True(button.X >= 0 && button.Right <= window.Bounds.Width);
            Assert.All(others.Where(o => o != button), o => Assert.False(o.Intersects(button), $"{o} tapa {button}"));
        }

        var save = window.GetVisualDescendants().OfType<Button>().Single(b => Equals(b.Content, TextLookup.Get("Canciones.Editor.Guardar")));
        Assert.True(Place(save).Bottom <= window.Bounds.Height && Place(box).Bottom <= Place(save).Y);
        window.Close();
    }

    /// <summary>
    /// Review of batch 28z: a screen of 1920×1080 at 150 % (1280×720) leaves 616
    /// for a window. The themes and the designer keep the second letter and
    /// their bottom buttons within reach there.
    /// </summary>
    [AvaloniaTheory]
    [InlineData("es")]
    [InlineData("en")]
    [InlineData("it")]
    [InlineData("pt-BR")]
    [InlineData("qps-ploc")]
    public void The_themes_and_the_designer_fit_at_150_percent(string language)
    {
        using var _ = new LanguageSettingsTests.InLanguage(language);
        var (width, height) = ScreenFit.Room(1920, 1008, 1.5);
        Assert.Equal((1264, 616), (width, height));

        var (themes, vm) = Themes((new IThemeRepositoryLibrary(DesignSamples.ThemeLibrary()), new FakeColorPicker()));
        Fits(themes, "EmphasisFontCombo", "EmphasisColorButton", "EmphasisColorBox", "SameColorButton");
        vm.RevertChangesCommand.Execute(null);
        Fits(Designer().Window, "EmphasisFontCombo");

        void Fits(Window window, params string[] names)
        {
            Assert.True(window.MinWidth <= width && window.MinHeight <= height, $"{window.MinWidth}x{window.MinHeight}");
            (window.Width, window.Height) = (window.MinWidth, window.MinHeight);
            ScreenBenchTests.Settle();
            foreach (var name in names)
            {
                var control = Named<Control>(window, name);
                control.BringIntoView();
                ScreenBenchTests.Settle();
                var scroll = control.FindAncestorOfType<ScrollViewer>()!;
                var at = control.TranslatePoint(default, scroll)!.Value;
                Assert.True(at.X >= -0.5 && at.X + control.Bounds.Width <= scroll.Bounds.Width + 0.5
                            && at.Y >= -0.5 && at.Y + control.Bounds.Height <= scroll.Bounds.Height + 0.5, $"{name}: {at} {control.Bounds.Size}");
            }

            foreach (var button in window.GetVisualDescendants().OfType<Button>()
                         .Where(b => b.IsEffectivelyVisible && b.Content is "Guardar" or "Cancelar" or "Guardar tema" or "Cerrar"))
            {
                var at = button.TranslatePoint(new Point(button.Bounds.Width, button.Bounds.Height), window)!.Value;
                Assert.True(at.X <= window.Bounds.Width && at.Y <= window.Bounds.Height, $"{button.Content}: {at}");
            }

            window.Close();
        }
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

    /// <summary>Review of batch 28z: leaving without saving keeps the theme as it was.</summary>
    [AvaloniaFact]
    public void What_is_not_saved_leaves_the_theme_as_it_was()
    {
        var from = (new IThemeRepositoryLibrary(DesignSamples.ThemeLibrary()), new FakeColorPicker { Answer = "#FF0000" });
        var (window, vm) = Themes(from);
        Named<ComboBox>(window, "EmphasisFontCombo").SelectedItem = "Arial";
        Click(window, Named<Button>(window, "EmphasisColorButton"));
        Assert.True(vm.IsDirty);

        vm.RevertChangesCommand.Execute(null);
        ScreenBenchTests.Settle();
        Assert.True(string.IsNullOrEmpty(Named<ComboBox>(window, "EmphasisFontCombo").Text));
        Assert.True(string.IsNullOrEmpty(Named<TextBox>(window, "EmphasisColorBox").Text));
        Assert.False(vm.IsDirty);

        // And closing over a change, saying that it is not to be saved.
        Named<TextBox>(window, "EmphasisColorBox").Text = "#00FF00";
        ScreenBenchTests.Settle();
        Assert.True(vm.IsDirty);
        vm.AskToSave = _ => false;
        window.Close();

        var (again, _) = Themes(from);
        Assert.True(string.IsNullOrEmpty(Named<TextBox>(again, "EmphasisColorBox").Text));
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

    /// <summary>Review of batch 28z: the two buttons below take the second letter with the rest.</summary>
    [AvaloniaFact]
    public void Apply_to_all_gives_it_to_every_slide_and_reset_takes_it_from_one()
    {
        var (window, vm, song) = Designer(themeEmphasis: "Segoe UI");
        var combo = Named<ComboBox>(window, "EmphasisFontCombo");
        combo.SelectedItem = "Arial";
        ScreenBenchTests.Settle();

        Click(window, Named<Button>(window, "ApplyToAllButton"));
        for (var i = 0; i < vm.SlideCount; i++)
        {
            Slide(window, i);
            Assert.Equal("Arial", combo.Text);
            Assert.Equal("Arial", Chosen(window));
        }

        Slide(window, 0);
        Click(window, Named<Button>(window, "ResetSlideButton"));
        Assert.Null(Chosen(window));
        Assert.Equal("Segoe UI", combo.Text);
        Slide(window, 1);
        Assert.Equal("Arial", combo.Text);

        Click(window, window.GetVisualDescendants().OfType<Button>().Single(b => Equals(b.Content, "Guardar")));
        Assert.Null(song.Sections[0].GetOverride()?.EmphasisFontFamily);
        Assert.Equal("Arial", song.Sections[1].GetOverride()!.EmphasisFontFamily);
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
