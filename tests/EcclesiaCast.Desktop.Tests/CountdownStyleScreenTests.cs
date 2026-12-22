using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Threading;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Desktop.Controls;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>Batch 28l, point 1: the countdown's styles on the screen and in its window.</summary>
public sealed class CountdownStyleScreenTests
{
    /// <summary>A moment that never changes: the countdown is pinned to it, not to the clock of the computer.</summary>
    private static readonly DateTimeOffset Fixed = new(2026, 12, 20, 9, 0, 0, TimeSpan.FromHours(-3));

    private static CountdownStyle Preset(string name) => CountdownStyle.Presets.Single(s => s.Name == name);

    /// <summary>Five minutes, paused: it reads the same at any hour of the computer.</summary>
    private static Countdown FiveMinutes(string heading, string finished) =>
        new(Fixed, heading, finished) { PausedLeft = TimeSpan.FromMinutes(5) };

    [AvaloniaFact]
    public void The_stand_ins_of_the_mac_draw_every_digit_as_wide()
    {
        // Segoe UI is Selawik on a Mac (it comes with the program): if its digits
        // were of different widths, the number would shift every second.
        foreach (var weight in new[] { FontWeight.Light, FontWeight.SemiBold })
        {
            var widths = Enumerable.Range(0, 10).Select(digit =>
            {
                var text = new TextBlock { Text = new string((char)('0' + digit), 4), FontSize = 260 };
                EcclesiaCast.Desktop.Platform.AvaloniaFontCatalog.Current.Face("Selawik", (int)weight, false).ApplyTo(text);
                text.Measure(Size.Infinity);
                return Math.Round(text.DesiredSize.Width, 1);
            }).Distinct().ToList();

            Assert.Single(widths);
        }
    }

    private static Color ColorOf(IBrush? brush) => ((ISolidColorBrush)brush!).Color;

    [AvaloniaFact]
    public void A_modern_countdown_is_drawn_with_its_box_capitals_scale_and_colours()
    {
        var view = new SlideView();
        var modern = Preset("Moderno");
        view.Countdown = FiveMinutes("Falta poco", "¡Listo!") with { Style = modern };

        var heading = view.FindControl<TextBlock>("CountdownHeading")!;
        var clock = view.FindControl<TextBlock>("CountdownClock")!;
        var panel = view.FindControl<Border>("CountdownPanel")!;

        Assert.Equal("FALTA POCO", heading.Text);
        Assert.Equal(ColorOf(new SolidColorBrush(Color.Parse("#7FD3FF"))), ColorOf(heading.Foreground));
        Assert.Equal(Color.Parse("#FFFFFF"), ColorOf(clock.Foreground));
        Assert.Equal(260 * 0.9, clock.FontSize, 6);
        Assert.Equal(FontWeight.SemiBold, clock.FontWeight);
        Assert.Equal(Color.Parse(CountdownLook.PanelColor), ColorOf(panel.Background));
        Assert.Equal(new Thickness(90, 50, 90, 60), panel.Padding);
        Assert.Equal(Color.Parse(modern.GlowColor), ((DropShadowEffect)clock.Effect!).Color);
        Assert.Equal(Color.Parse(modern.GlowColor), ((DropShadowEffect)heading.Effect!).Color);
    }

    [AvaloniaFact]
    public void A_light_style_draws_the_number_in_light_and_glows_in_its_colour()
    {
        var view = new SlideView();
        var elegant = Preset("Elegante");
        view.Countdown = FiveMinutes("Empezamos en", "") with { Style = elegant };

        var clock = view.FindControl<TextBlock>("CountdownClock")!;
        var heading = view.FindControl<TextBlock>("CountdownHeading")!;

        // «Light» is asked; the face the font really has for it may be a regular one, but never the bold.
        Assert.True(clock.FontWeight < FontWeight.SemiBold);
        Assert.Equal(Color.Parse("#FFF8E8"), ColorOf(clock.Foreground));
        Assert.Equal(Color.Parse("#E8C77A"), ColorOf(heading.Foreground));
        Assert.Equal("Empezamos en", heading.Text);
        Assert.Equal(Color.Parse("#1A1206"), ((DropShadowEffect)clock.Effect!).Color);
        Assert.Equal(Colors.Transparent, ColorOf(view.FindControl<Border>("CountdownPanel")!.Background));
        Assert.Equal(new Thickness(0), view.FindControl<Border>("CountdownPanel")!.Padding);
    }

    [AvaloniaFact]
    public void Changing_the_style_of_the_one_that_runs_redraws_it_in_place()
    {
        var view = new SlideView();
        view.Countdown = FiveMinutes("Empezamos en", "");
        var clock = view.FindControl<TextBlock>("CountdownClock")!;
        Assert.Equal(260, clock.FontSize);

        view.Countdown = view.Countdown with { Style = Preset("Grande") };

        Assert.Equal(260 * 1.35, clock.FontSize, 6);
        Assert.Equal("EMPEZAMOS EN", view.FindControl<TextBlock>("CountdownHeading")!.Text);

        view.Countdown = view.Countdown with { Style = CountdownStyle.Classic };

        Assert.Equal(260, clock.FontSize);
        Assert.Equal("Empezamos en", view.FindControl<TextBlock>("CountdownHeading")!.Text);
    }

    [AvaloniaFact]
    public void The_closing_words_keep_their_size_whatever_the_scale()
    {
        var view = new SlideView();
        view.Countdown = new Countdown(Fixed, "Empezamos en", "¡Bienvenidos!") { Style = Preset("Grande") };

        var clock = view.FindControl<TextBlock>("CountdownClock")!;
        Assert.Equal("¡Bienvenidos!", clock.Text);
        Assert.Equal(CountdownLook.FinishedSize, clock.FontSize);
        Assert.False(view.FindControl<TextBlock>("CountdownHeading")!.IsVisible);
    }

    [AvaloniaFact]
    public void The_stage_and_the_multiview_get_the_style_with_the_screen()
    {
        // Both draw the countdown with a ProjectedView, which hands it to the same slide view.
        var view = new ProjectedView { Countdown = FiveMinutes("Falta", "") with { Style = Preset("Moderno") } };
        var window = new Window { Content = view };
        window.Show();
        Dispatcher.UIThread.RunJobs();

        var clock = view.GetLogicalDescendants().OfType<SlideView>().Single().FindControl<TextBlock>("CountdownClock")!;
        Assert.Equal(260 * 0.9, clock.FontSize, 6);
        window.Close();
    }

    [AvaloniaFact]
    public void The_window_offers_every_ready_style_and_a_click_puts_it_in_the_preview()
    {
        var countdown = new CountdownViewModel(CountdownSettings.Default, false);
        var window = new CountdownWindow(countdown);
        window.Show();
        Dispatcher.UIThread.RunJobs();

        var buttons = window.FindControl<WrapPanel>("PresetPanel")!.Children.OfType<Button>().ToList();
        Assert.Equal(CountdownStyle.Presets.Select(s => s.Name), buttons.Select(AutomationProperties.GetName));

        buttons.Single(b => AutomationProperties.GetName(b) == "Moderno")
            .RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
        Dispatcher.UIThread.RunJobs();

        var preview = window.FindControl<SlideView>("Preview")!;
        Assert.Equal("Moderno", countdown.Style.Name);
        Assert.Equal("EMPEZAMOS EN", preview.FindControl<TextBlock>("CountdownHeading")!.Text);
        Assert.Equal("5:00", preview.FindControl<TextBlock>("CountdownClock")!.Text);
        Assert.Equal(260 * 0.9, preview.FindControl<TextBlock>("CountdownClock")!.FontSize, 6);
        window.Close();
    }

    [AvaloniaFact]
    public void The_preview_follows_the_words_and_the_colour_picked()
    {
        var picker = new FakeColorPicker { Answer = "#FF8800" };
        var countdown = new CountdownViewModel(CountdownSettings.Default, false, colorPicker: picker);
        var window = new CountdownWindow(countdown);
        window.Show();
        Dispatcher.UIThread.RunJobs();

        countdown.Heading = "Ya casi";
        window.FindControl<Button>("ClockSwatch")!.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
        Dispatcher.UIThread.RunJobs();

        var preview = window.FindControl<SlideView>("Preview")!;
        Assert.Equal("Ya casi", preview.FindControl<TextBlock>("CountdownHeading")!.Text);
        Assert.Equal(Color.Parse("#FF8800"), ColorOf(preview.FindControl<TextBlock>("CountdownClock")!.Foreground));
        Assert.Equal(Color.Parse("#FF8800"), ColorOf(window.FindControl<Button>("ClockSwatch")!.Background));
        Assert.Equal(CountdownSettings.Default.Style.ClockColor, picker.AskedWith);
        window.Close();
    }

    [AvaloniaFact]
    public void A_style_picked_in_the_window_is_what_the_countdown_and_the_settings_carry()
    {
        var countdown = new CountdownViewModel(CountdownSettings.Default, false, () => Fixed);
        var window = new CountdownWindow(countdown);
        window.Show();
        Dispatcher.UIThread.RunJobs();
        countdown.UseStyle(Preset("Neón"));

        DialogWindowTests.Press(window, "Proyectar");

        Assert.Equal("Neón", countdown.Choice!.Countdown!.Style.Name);
        Assert.Equal("Neón", countdown.Choice.Settings.Style.Name);
    }

    [AvaloniaFact]
    public void A_typeface_written_and_not_left_counts_when_it_is_projected()
    {
        // Enter presses «Proyectar» with the focus still in the box, as WPF reads the boxes then.
        var countdown = new CountdownViewModel(CountdownSettings.Default, false, () => Fixed);
        var window = new CountdownWindow(countdown);
        window.Show();
        Dispatcher.UIThread.RunJobs();
        window.FindControl<ComboBox>("ClockFontBox")!.Text = "Georgia";

        DialogWindowTests.Press(window, "Proyectar");

        Assert.Equal("Georgia", countdown.Choice!.Countdown!.Style.ClockFont);
        Assert.Equal("Georgia", countdown.Choice.Settings.Style.ClockFont);
    }

    [AvaloniaFact]
    public void The_tab_lists_the_ready_styles()
    {
        var tab = new CountdownTab();
        var list = tab.FindControl<ComboBox>("CountdownStyleList")!;

        Assert.NotNull(list);
        Assert.Equal("Estilo de la cuenta regresiva", AutomationProperties.GetName(list));
    }
}
