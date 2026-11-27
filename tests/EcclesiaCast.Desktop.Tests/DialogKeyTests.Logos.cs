using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Core.Logos;
using EcclesiaCast.Desktop.Controls;
using EcclesiaCast.Desktop.Services;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.ScreenSamples;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>The keys and the mouse of the logos window (batch 17a).</summary>
public sealed partial class DialogKeyTests
{
    private static (LogoManagerWindow Window, ILogoRepository Logos, Func<bool> Closed) LogosWindow(
        bool textFirst = false)
    {
        var logos = DesignSamples.Logos(textFirst);
        var window = LogoSample.Make(logos);
        return (window, logos, Open(window));
    }

    private static Logo Saved(ILogoRepository logos, string name) =>
        logos.GetAll().Single(logo => logo.Name == name);

    [AvaloniaTheory]
    [InlineData(false, null)]
    [InlineData(false, "LogosList")]
    [InlineData(false, "NameBox")]
    [InlineData(false, "KindBox")]
    [InlineData(false, "ScalingBox")]
    [InlineData(false, "FillMediaBox")]
    [InlineData(false, "FixedSizeCheck")]
    [InlineData(false, "PreviewFrame")]
    [InlineData(true, "TextBoxField")]
    [InlineData(true, "FontCombo")]
    [InlineData(true, "BoldCheck")]
    public void The_logos_do_not_close_with_enter_or_escape(bool textFirst, string? focused)
    {
        var (window, _, closed) = LogosWindow(textFirst);
        if (focused is not null)
            FocusOn(Target(window, focused));

        Hit(window, PhysicalKey.Enter);

        Assert.False(closed());
        Assert.False(Named<CheckBox>(window, "FixedSizeCheck").IsChecked);
        Assert.True(Named<CheckBox>(window, "BoldCheck").IsChecked);
        Assert.False(Named<ComboBox>(window, "KindBox").IsDropDownOpen);
        Assert.False(Named<ComboBox>(window, "ScalingBox").IsDropDownOpen);
        Assert.False(Named<ComboBox>(window, "FillMediaBox").IsDropDownOpen);

        // As in Windows, the window has no button for Esc.
        Hit(window, PhysicalKey.Escape);

        Assert.False(closed());
        window.Close();
    }

    [AvaloniaFact]
    public void Enter_on_done_closes_the_logos()
    {
        var (window, _, closed) = LogosWindow();
        FocusOn(Named<Button>(window, "DoneButton"));

        Hit(window, PhysicalKey.Enter);

        Assert.True(closed());
    }

    [AvaloniaFact]
    public void The_logos_open_at_the_top_of_the_form_and_walking_them_changes_nothing()
    {
        var (window, logos, _) = LogosWindow();
        var before = logos.GetAll().Select(LogoForm).ToList();
        var scroll = Named<StackPanel>(window, "Fields").FindAncestorOfType<ScrollViewer>()!;
        var list = Named<ListBox>(window, "LogosList");

        Assert.Equal(0, scroll.Offset.Y);

        FocusOn(Target(window, "LogosList"));
        Press(window, PhysicalKey.ArrowDown, RawInputModifiers.None);
        Assert.Equal(1, list.SelectedIndex);
        Assert.Equal("Jóvenes", Named<TextBox>(window, "NameBox").Text);
        Assert.True(Named<StackPanel>(window, "TextPanel").IsVisible);
        Assert.False(Named<StackPanel>(window, "FilePanel").IsVisible);

        Press(window, PhysicalKey.ArrowUp, RawInputModifiers.None);
        Assert.Equal("General", Named<TextBox>(window, "NameBox").Text);
        Assert.True(Named<StackPanel>(window, "FilePanel").IsVisible);
        Assert.False(Named<CheckBox>(window, "MuteCheck").IsVisible);

        window.Close();
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(before, logos.GetAll().Select(LogoForm));
    }

    private static Presentation.ViewModels.LogoForm LogoForm(Logo logo) =>
        Presentation.ViewModels.LogoForm.Of(logo);

    [AvaloniaFact]
    public void What_the_fields_say_is_written_on_closing_and_the_preview_follows_at_once()
    {
        var (window, logos, _) = LogosWindow();
        var preview = Named<SlideView>(window, "Preview");

        Named<TextBox>(window, "NameBox").Text = "Domingo";
        Named<ComboBox>(window, "PresetBox").SelectedIndex = 2;
        Dispatcher.UIThread.RunJobs();

        Assert.True(Named<CheckBox>(window, "FixedSizeCheck").IsChecked);
        Assert.True(Named<StackPanel>(window, "SizeRow").IsEnabled);
        Assert.Equal(1280, preview.Logo!.FrameWidth);

        window.Close();
        Dispatcher.UIThread.RunJobs();

        var saved = Saved(logos, "Domingo");
        Assert.Equal(1280, saved.FrameWidth);
        Assert.Equal(720, saved.FrameHeight);
    }

    [AvaloniaFact]
    public void Another_kind_of_logo_shows_its_fields_and_offers_its_borders()
    {
        var (window, logos, _) = LogosWindow();
        var kind = Named<ComboBox>(window, "KindBox");
        var fills = Named<ComboBox>(window, "FillMediaBox");

        FocusOn(fills);
        Press(window, PhysicalKey.ArrowDown, RawInputModifiers.None);
        var chosen = FillOptionsBox.Selected(fills)!;
        Assert.NotEqual(0, chosen.Id);

        FocusOn(kind);
        Press(window, PhysicalKey.ArrowDown, RawInputModifiers.None);

        Assert.Equal(1, kind.SelectedIndex);
        Assert.True(Named<CheckBox>(window, "MuteCheck").IsVisible);
        Assert.Equal(chosen.Id, FillOptionsBox.Selected(fills)!.Id);

        Press(window, PhysicalKey.ArrowDown, RawInputModifiers.None);

        Assert.Equal(2, kind.SelectedIndex);
        Assert.True(Named<StackPanel>(window, "TextPanel").IsVisible);
        Assert.False(Named<StackPanel>(window, "FilePanel").IsVisible);

        window.Close();
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(LogoKind.Text, Saved(logos, "General").Kind);
    }

    [AvaloniaFact]
    public void The_arrows_the_drag_and_the_wheel_frame_the_logo()
    {
        var (window, _, _) = LogosWindow();
        var frame = Named<Border>(window, "PreviewFrame");
        var x = Named<NumericField>(window, "OffsetXField");
        var y = Named<NumericField>(window, "OffsetYField");

        FocusOn(frame);
        Press(window, PhysicalKey.ArrowRight, RawInputModifiers.None);
        Press(window, PhysicalKey.ArrowDown, RawInputModifiers.Shift);

        Assert.Equal(0.1, x.Value, 3);
        Assert.Equal(1, y.Value, 3);

        DialogWindowTests.Press(window, "Reencuadrar");
        Dispatcher.UIThread.RunJobs();

        // The screen is drawn 16:9 in the middle of the box.
        var preview = Named<SlideView>(window, "Preview");
        var width = Math.Min(preview.Bounds.Width, preview.Bounds.Height * 16 / 9);
        var middle = frame.TranslatePoint(new Point(frame.Bounds.Width / 2, frame.Bounds.Height / 2), window)!.Value;

        window.MouseDown(middle, MouseButton.Left);
        window.MouseMove(middle + new Point(width / 10, -width * 9 / 16 / 5));
        window.MouseUp(middle, MouseButton.Left);
        window.MouseMove(middle + new Point(40, 40));
        window.MouseWheel(middle, new Vector(0, 1));
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(10, x.Value, 1);
        Assert.Equal(-20, y.Value, 1);
        Assert.Equal(105, Named<NumericField>(window, "ZoomField").Value);
        window.Close();
    }

    [AvaloniaFact]
    public void A_text_logo_is_not_moved_with_the_arrows()
    {
        var (window, _, _) = LogosWindow(textFirst: true);
        FocusOn(Named<Border>(window, "PreviewFrame"));

        Press(window, PhysicalKey.ArrowRight, RawInputModifiers.Shift);

        Assert.Equal(0, Named<NumericField>(window, "OffsetXField").Value);
        window.Close();
    }

    [AvaloniaFact]
    public void The_buttons_of_the_list_add_copy_and_order_and_the_list_shows_the_new_name()
    {
        var (window, logos, _) = LogosWindow();
        var list = Named<ListBox>(window, "LogosList");
        var name = Named<TextBox>(window, "NameBox");

        DialogWindowTests.Press(window, "➕");
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(3, list.ItemCount);
        Assert.Equal("Logo nuevo", name.Text);
        Assert.True(name.IsFocused);
        Assert.Equal("Logo nuevo", name.SelectedText);

        name.Text = "Campamento";
        DialogWindowTests.Press(window, "⧉");
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(4, list.ItemCount);
        Assert.Equal("Campamento (copia)", name.Text);

        DialogWindowTests.Press(window, "↑");
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(2, list.SelectedIndex);
        Assert.Equal(
            ["General", "Jóvenes", "Campamento (copia)", "Campamento"],
            logos.GetAll().Select(logo => logo.Name));

        // Closing writes what was waiting; until then the list says the old name.
        name.Text = "Retiro";
        window.Close();
        Dispatcher.UIThread.RunJobs();

        Assert.Contains("Retiro", logos.GetAll().Select(logo => logo.Name));
        Assert.Contains(
            "Retiro",
            ((IEnumerable<LogoListRow>)list.ItemsSource!).Select(row => row.Name));
    }

    [AvaloniaFact]
    public void The_file_and_the_colour_chosen_reach_the_logo()
    {
        var logos = DesignSamples.Logos(false);
        var picture = DesignSamples.Picture();
        var window = LogoSample.Make(
            logos,
            dialogs: LibrarySamples.Sample.Of<IDialogs>(("OpenFile", picture)),
            colorPicker: LibrarySamples.Sample.Of<IColorPicker>(("Pick", "#AA2200")));
        Open(window);

        DialogWindowTests.Press(window, "➕");
        DialogWindowTests.Press(window, "Examinar…");
        Dispatcher.UIThread.RunJobs();

        // A logo that still had its starting name takes the one of the file.
        Assert.Equal(picture, Named<TextBox>(window, "PathBox").Text);
        Assert.Equal(Path.GetFileNameWithoutExtension(picture), Named<TextBox>(window, "NameBox").Text);

        var palette = Named<Button>(window, "BackColorButton");
        FocusOn(palette);
        Hit(window, PhysicalKey.Enter);

        Assert.Equal("#AA2200", Named<TextBox>(window, "BackColorBox").Text);
        window.Close();
        Dispatcher.UIThread.RunJobs();

        var saved = Saved(logos, Path.GetFileNameWithoutExtension(picture));
        Assert.Equal(picture, saved.Path);
        Assert.Equal("#AA2200", saved.BackgroundColor);
    }

    [AvaloniaFact]
    public void The_line_of_the_list_is_redrawn_when_the_logo_is_written()
    {
        var timer = new HandTimer();
        var window = LogoSample.Make(DesignSamples.Logos(false), timer);
        Open(window);

        Named<TextBox>(window, "NameBox").Text = "Domingo";
        timer.Fire();
        Dispatcher.UIThread.RunJobs();

        var line = (Control)Target(window, "LogosList");
        Assert.Contains(line.GetVisualDescendants().OfType<TextBlock>(), text => text.Text == "Domingo");
        window.Close();
    }
}
