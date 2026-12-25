using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Desktop.Controls;
using EcclesiaCast.Desktop.Services;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.ScreenSamples;
using Sample = EcclesiaCast.ScreenSamples.LibrarySamples.Sample;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>The keys and the mouse of the media properties (batch 17a).</summary>
public sealed partial class DialogKeyTests
{
    /// <summary>The window over a video, whose every kind of control shows.</summary>
    private static (MediaInspectorWindow Window, MediaItem Item, Func<bool> Closed) Inspector(
        MediaItem? item = null, RecordingShell? shell = null)
    {
        item ??= DesignSamples.Video();
        var window = MediaInspectorSample.Make(item, shell: shell);
        return (window, item, Open(window));
    }

    [AvaloniaTheory]
    [InlineData("NameBox")]
    [InlineData("CategoryBox")]
    [InlineData("BehaviorBox")]
    [InlineData("FillMediaBox")]
    [InlineData("NextMediaBox")]
    [InlineData("FixedSizeCheck")]
    [InlineData("MuteCheck")]
    [InlineData("VolSlider")]
    [InlineData("PreviewFrame")]
    public void The_media_properties_do_nothing_with_enter(string focused)
    {
        var (window, item, closed) = Inspector();
        item.Name = "Sin guardar";
        var target = Target(window, focused);
        FocusOn(target);

        Hit(window, PhysicalKey.Enter);

        Assert.False(closed());
        Assert.False(Named<CheckBox>(window, "FixedSizeCheck").IsChecked);
        Assert.False(Named<CheckBox>(window, "MuteCheck").IsChecked);
        Assert.DoesNotContain(
            new[] { "CategoryBox", "BehaviorBox", "FillMediaBox", "NextMediaBox" },
            name => Named<ComboBox>(window, name).IsDropDownOpen);
        Assert.Equal("Sin guardar", item.Name);
        window.Close();
    }

    [AvaloniaTheory]
    [InlineData("NameBox")]
    [InlineData("CategoryBox")]
    [InlineData("BehaviorBox")]
    [InlineData("FixedSizeCheck")]
    [InlineData("VolSlider")]
    [InlineData("PreviewFrame")]
    [InlineData("SaveButton")]
    public void The_media_properties_escape_cancels(string focused)
    {
        var (window, item, closed) = Inspector();
        item.Name = "Sin guardar";
        FocusOn(Target(window, focused));

        Hit(window, PhysicalKey.Escape);

        Assert.True(closed());
        Assert.False(window.Accepted);
        Assert.Equal("Sin guardar", item.Name);
    }

    [AvaloniaTheory]
    [InlineData("SaveButton", true)]
    [InlineData("CancelButton", false)]
    public void Enter_on_a_button_of_the_media_properties_presses_it(string button, bool saves)
    {
        var (window, item, closed) = Inspector();
        Named<TextBox>(window, "NameBox").Text = "Otro nombre";
        FocusOn(Named<Button>(window, button));

        Hit(window, PhysicalKey.Enter);

        Assert.True(closed());
        Assert.Equal(saves, window.Accepted);
        Assert.Equal(saves ? "Otro nombre" : DesignSamples.Video().Name, item.Name);
    }

    [AvaloniaFact]
    public void The_arrows_nudge_the_picture_as_soon_as_the_window_opens()
    {
        var (window, _, _) = Inspector();
        var x = Named<NumericField>(window, "OffsetXField");
        var y = Named<NumericField>(window, "OffsetYField");

        Assert.Same(Named<Border>(window, "PreviewFrame"), window.FocusManager!.GetFocusedElement());
        Press(window, PhysicalKey.ArrowRight, RawInputModifiers.None);
        Press(window, PhysicalKey.ArrowRight, RawInputModifiers.None);
        Press(window, PhysicalKey.ArrowDown, RawInputModifiers.Shift);

        Assert.Equal(0.2, x.Value, 3);
        Assert.Equal(1, y.Value, 3);

        Press(window, PhysicalKey.ArrowLeft, RawInputModifiers.Shift);
        Press(window, PhysicalKey.ArrowUp, RawInputModifiers.None);
        Assert.Equal(-0.8, x.Value, 3);
        Assert.Equal(0.9, y.Value, 3);
        window.Close();
    }

    [AvaloniaFact]
    public void Dragging_and_the_wheel_frame_the_picture_and_reframe_takes_it_back()
    {
        var (window, _, _) = Inspector();
        var frame = Named<Border>(window, "PreviewFrame");
        var preview = Named<FramedMediaPreview>(window, "Preview");
        var middle = frame.TranslatePoint(new Point(frame.Bounds.Width / 2, frame.Bounds.Height / 2), window)!.Value;

        // The screen is a part of the frame: around it there is room for what is left out.
        Assert.InRange(preview.ScreenWidth, 100, frame.Bounds.Width - 10);
        Assert.InRange(preview.ScreenHeight, 50, frame.Bounds.Height - 10);

        window.MouseDown(middle, MouseButton.Left);
        // Far enough from the middle and the edges, where the magnet holds.
        window.MouseMove(middle + new Point(preview.ScreenWidth / 10, -preview.ScreenHeight * 0.3));
        window.MouseUp(middle, MouseButton.Left);
        window.MouseMove(middle + new Point(40, 40));
        window.MouseWheel(middle, new Vector(0, 1));
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(10, Named<NumericField>(window, "OffsetXField").Value, 1);
        Assert.Equal(-30, Named<NumericField>(window, "OffsetYField").Value, 1);
        Assert.Equal(105, Named<NumericField>(window, "ZoomField").Value);
        Assert.Equal(1.05, preview.Media!.Zoom, 3);

        DialogWindowTests.Press(window, "Reencuadrar");
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(0, Named<NumericField>(window, "OffsetXField").Value);
        Assert.Equal(0, Named<NumericField>(window, "OffsetYField").Value);
        Assert.Equal(100, Named<NumericField>(window, "ZoomField").Value);
        Assert.Equal(1, preview.Media!.Zoom, 3);
        window.Close();
    }

    [AvaloniaFact]
    public void What_the_fields_say_reaches_the_media_on_save()
    {
        var (window, item, _) = Inspector();

        Named<ComboBox>(window, "PresetBox").SelectedIndex = 2;
        ((TextBox)Target(window, "CategoryBox")).Text = "Afiches";
        var fills = Named<ComboBox>(window, "FillMediaBox");
        FocusOn(fills);
        // The headings of the list cannot be chosen: the arrows go past them.
        for (var press = 0; press < 3; press++)
        {
            Press(window, PhysicalKey.ArrowDown, RawInputModifiers.None);
            Assert.NotNull(FillOptionsBox.Selected(fills));
        }

        var chosen = FillOptionsBox.Selected(fills)!;
        Named<Button>(window, "ClearDateButton").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Named<Slider>(window, "VolSlider").Value = 35;
        Dispatcher.UIThread.RunJobs();

        Assert.True(Named<CheckBox>(window, "FixedSizeCheck").IsChecked);
        Assert.True(Named<StackPanel>(window, "SizeRow").IsEnabled);
        Assert.Equal("Volumen: 35", Named<TextBlock>(window, "VolumeLabel").Text);
        Assert.StartsWith("Sin fecha", Named<TextBlock>(window, "EventDateNote").Text);

        DialogWindowTests.Press(window, "Guardar");

        Assert.True(window.Accepted);
        Assert.Equal(1280, item.FrameWidth);
        Assert.Equal(720, item.FrameHeight);
        Assert.Equal("Afiches", item.Category);
        Assert.Equal(chosen.Id == 0 ? null : chosen.Id, item.FillMediaId);
        Assert.Null(item.EventDate);
        Assert.Equal(35, item.Volume);
    }

    [AvaloniaFact]
    public void The_next_media_is_asked_only_when_it_follows_and_the_file_is_shown()
    {
        var item = DesignSamples.Video();
        item.Path = DesignSamples.Picture();
        var shell = new RecordingShell();
        var (window, _, _) = Inspector(item, shell);

        Assert.True(Named<StackPanel>(window, "NextPanel").IsVisible);
        Named<ComboBox>(window, "EndBox").SelectedIndex = 0;
        Assert.False(Named<StackPanel>(window, "NextPanel").IsVisible);

        Named<Button>(window, "LocationButton").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

        Assert.Equal([item.Path], shell.Opened);
        window.Close();
    }

    // ── The rule of a tab ────────────────────────────────────────

    private static (MediaTabRuleWindow Window, Func<bool> Closed) TabRule()
    {
        var window = new MediaTabRuleWindow(
            "Anuncios", new MediaTabRule(MediaTabMode.Foreground, true, false, MediaSlideshow.Random, 8));
        return (window, Open(window));
    }

    [AvaloniaTheory]
    [InlineData(null)]
    [InlineData("SecondsBox")]
    [InlineData("ForegroundRadio")]
    [InlineData("ShowRandomRadio")]
    [InlineData("LogoCheck")]
    [InlineData("MuteCheck")]
    [InlineData("SaveButton")]
    public void The_tab_rule_enter_saves_from_every_control(string? focused)
    {
        var (window, closed) = TabRule();
        if (focused is not null)
            FocusOn(Named<Control>(window, focused));

        Hit(window, PhysicalKey.Enter);

        Assert.True(closed());
        Assert.True(window.Accepted);
        Assert.Equal(
            new MediaTabRule(MediaTabMode.Foreground, true, false, MediaSlideshow.Random, 8), window.Rule);
    }

    [AvaloniaTheory]
    [InlineData(null)]
    [InlineData("SecondsBox")]
    [InlineData("ForegroundRadio")]
    [InlineData("MuteCheck")]
    [InlineData("SaveButton")]
    public void The_tab_rule_escape_cancels(string? focused)
    {
        var (window, closed) = TabRule();
        if (focused is not null)
            FocusOn(Named<Control>(window, focused));

        Hit(window, PhysicalKey.Escape);

        Assert.True(closed());
        Assert.False(window.Accepted);
    }

    [AvaloniaFact]
    public void The_tab_rule_shows_the_brightness_and_the_animation_and_saves_them_untouched()
    {
        var rule = new MediaTabRule(
            MediaTabMode.Background, false, false, MediaSlideshow.Sequential, 8, MediaTransition.Zoom, 1500, -40);
        var window = new MediaTabRuleWindow("Fondos", rule);
        var closed = Open(window);

        Assert.Equal(-40, Named<NumericField>(window, "BrightnessField").Value);
        Assert.Equal((int)MediaTransition.Zoom, Named<ComboBox>(window, "TransitionCombo").SelectedIndex);
        Assert.Equal("1,5", (Named<ComboBox>(window, "TransitionLengthCombo").SelectedItem as ComboBoxItem)?.Content);
        Named<CheckBox>(window, "MuteCheck").IsChecked = true;

        Hit(window, PhysicalKey.Enter);

        Assert.True(closed());
        Assert.Equal(rule with { Muted = true }, window.Rule);
    }

    [AvaloniaFact]
    public void The_tab_rule_saves_a_new_brightness_animation_and_length()
    {
        var (window, closed) = TabRule();
        Named<NumericField>(window, "BrightnessField").Value = 30;
        Named<ComboBox>(window, "TransitionCombo").SelectedIndex = (int)MediaTransition.Slide;
        var lengths = Named<ComboBox>(window, "TransitionLengthCombo");
        lengths.SelectedItem = lengths.Items.OfType<ComboBoxItem>().Single(i => (int)i.Tag! == 2000);

        Hit(window, PhysicalKey.Enter);

        Assert.True(closed());
        Assert.Equal(
            new MediaTabRule(MediaTabMode.Foreground, true, false, MediaSlideshow.Random, 8, MediaTransition.Slide, 2000, 30),
            window.Rule);
    }

    [AvaloniaFact]
    public void A_cut_between_media_has_no_length_to_choose()
    {
        var (window, _) = TabRule();
        var length = Named<StackPanel>(window, "TransitionLengthPanel");
        Assert.True(length.IsEnabled);

        Named<ComboBox>(window, "TransitionCombo").SelectedIndex = (int)MediaTransition.None;
        Dispatcher.UIThread.RunJobs();

        Assert.False(length.IsEnabled);
        window.Close();
    }

    [AvaloniaFact]
    public void The_tab_rule_turns_off_what_does_not_go_together()
    {
        var (window, _) = TabRule();
        var logo = Named<CheckBox>(window, "LogoCheck");
        var presentation = Named<CheckBox>(window, "PresentationCheck");
        var seconds = Named<StackPanel>(window, "SlideshowOptions");

        Assert.True(logo.IsEnabled);
        Assert.False(presentation.IsEnabled);
        Assert.True(seconds.IsEnabled);

        Named<RadioButton>(window, "BackgroundRadio").IsChecked = true;
        Named<RadioButton>(window, "ShowOffRadio").IsChecked = true;
        Dispatcher.UIThread.RunJobs();

        Assert.False(logo.IsEnabled);
        Assert.False(logo.IsChecked);
        Assert.True(presentation.IsEnabled);
        Assert.False(seconds.IsEnabled);

        presentation.IsChecked = true;
        DialogWindowTests.Press(window, "Guardar");

        Assert.True(window.Presentation);
        Assert.Equal(new MediaTabRule(MediaTabMode.Background, false, false, MediaSlideshow.Off, 8), window.Rule);
    }

    [AvaloniaFact]
    public void The_date_is_chosen_in_a_calendar_that_a_click_opens()
    {
        var (window, _, _) = Inspector();
        var picker = Named<CalendarDatePicker>(window, "EventDatePicker");
        var text = picker.GetVisualDescendants().OfType<TextBox>().Single();
        var middle = text.TranslatePoint(new Point(text.Bounds.Width / 3, text.Bounds.Height / 2), window)!.Value;

        Assert.True(text.IsReadOnly);
        Assert.Equal(DayOfWeek.Monday, picker.FirstDayOfWeek);

        window.MouseDown(middle, MouseButton.Left);
        window.MouseUp(middle, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();

        Assert.True(picker.IsDropDownOpen);
        picker.IsDropDownOpen = false;

        picker.SelectedDate = new DateTime(2099, 5, 10);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("10/5/2099", text.Text);
        Assert.Contains("12/05/2099", Named<TextBlock>(window, "EventDateNote").Text);
        window.Close();
    }
}
