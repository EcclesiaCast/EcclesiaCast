using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using EcclesiaCast.Core.Ui;
using EcclesiaCast.Desktop.Controls;
using EcclesiaCast.Desktop.Platform;
using EcclesiaCast.Desktop.Services;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>
/// The welcome tour and the tutorials over the Mac window (batch 21c), with
/// real keys and presses. The windows that need the local server (phone, OBS)
/// are only written down: nothing here opens a port.
/// </summary>
public sealed partial class MainWindowTests
{
    /// <summary>The window as the Mac program sets it up, and the windows its tutorials asked for.</summary>
    private static (OpenWindow Open, List<string> Asked) TourWindow()
    {
        var platform = new AvaloniaPlatformInfo();
        var open = new OpenWindow(platform: platform);
        var songs = open.Sample.Songs;
        var windows = new TutorialWindows(
            open.Sample.Themes,
            new SongSaver(songs, NotOnMacYet.Silent<ITextPrompt>()),
            songs,
            PlatformServices.Paths,
            platform,
            NotOnMacYet.Silent<IClipboardText>(),
            NotOnMacYet.Silent<IDialogs>(),
            new RecordingShell(),
            NotOnMacYet.Silent<IBroadcastDialog>(),
            open.Sample.Settings);
        var asked = new List<string>();
        open.Window.AttachTutorialWindows((vm, id) =>
        {
            asked.Add(id);
            return id is TourActions.Broadcast or TourActions.Remote ? null : windows.Create(vm, id);
        });
        open.Window.Height = 800;
        Dispatcher.UIThread.RunJobs();
        return (open, asked);
    }

    private static WelcomeTourOverlay TourOf(OpenWindow open) => open.Window.TourLayer;

    private static Button CardButton(OpenWindow open, string name) => TourOf(open).FindControl<Button>(name)!;

    private static string CardText(OpenWindow open, string name) => TourOf(open).FindControl<TextBlock>(name)!.Text!;

    private static void Settle()
    {
        Dispatcher.UIThread.RunJobs();
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        Dispatcher.UIThread.RunJobs();
    }

    /// <summary>How the window is folded and what it shows: the tour must leave all of it as it was.</summary>
    private static string ViewOf(OpenWindow open)
    {
        var layout = open.Window.Layout;
        var tool = open.Named<Panel>("ToolsTabs").Children.OfType<RadioButton>().Single(r => r.IsChecked == true).Name;
        return string.Join(' ', layout.ToolsCollapsed, layout.LibraryCollapsed, layout.PlaylistCollapsed,
            layout.MediaCollapsed, layout.LeftRail, open.Vm.IsBibleTabActive, open.Vm.IsBibleGridView, open.Vm.MergedTab, tool);
    }

    [AvaloniaFact]
    public void On_the_Mac_the_welcome_tour_says_cmd_and_leaves_out_PowerPoint_and_on_Windows_it_does_not()
    {
        string Bible(OpenWindow open)
        {
            open.Choose(MenuRequest.WelcomeTour);
            Settle();
            var text = string.Join(' ', open.Window.TourLayer.Steps.Select(s => s.Text));
            open.Window.TourLayer.Stop();
            return text;
        }

        using (var mac = new OpenWindow(mac: true))
        {
            var text = Bible(mac);
            Assert.Contains("⌘+clic", text, StringComparison.Ordinal);
            Assert.DoesNotContain("Ctrl", text, StringComparison.Ordinal);
            Assert.DoesNotContain("PowerPoint", text, StringComparison.Ordinal);
        }

        using var windows = new OpenWindow();
        var onWindows = Bible(windows);
        Assert.Contains("Ctrl+clic", onWindows, StringComparison.Ordinal);
        Assert.Contains("PowerPoint", onWindows, StringComparison.Ordinal);
        Assert.DoesNotContain('⌘', onWindows);
    }

    [AvaloniaFact]
    public void Every_part_the_tour_and_the_tutorials_name_is_in_the_window()
    {
        var (open, _) = TourWindow();
        using var _open = open;
        var mac = new AvaloniaPlatformInfo();
        var missing = new List<string>();

        var steps = TutorialFile.LoadBuiltIn().SelectMany(t => t.Steps).Concat(WelcomeTour.Steps);
        foreach (var step in TourParts.StepsHere([.. steps], mac))
        {
            foreach (var name in TourParts.ElementsOf(step))
            {
                if (MainWindow.ElementNamed(open.Window, TourParts.ElementOf(name)) is null)
                    missing.Add(name);
            }
        }

        Assert.Empty(missing.Distinct());

        // The boxes that are in this window have their steps.
        var lit = TourParts.StepsHere([.. steps], mac).SelectMany(TourParts.ElementsOf).ToHashSet();
        Assert.Contains("PreviewFirstCheck", lit);
        Assert.Contains("MediaStreamCheck", lit);
        Assert.Contains("OverlayStreamBox", lit);
    }

    [AvaloniaFact]
    public void The_welcome_tour_lights_each_part_with_the_keys_and_leaves_the_window_as_it_was()
    {
        var (open, _) = TourWindow();
        using var _open = open;
        var before = ViewOf(open);

        open.Choose(MenuRequest.WelcomeTour);
        Settle();
        var tour = TourOf(open);
        Assert.True(tour.IsRunning);
        Assert.True(tour.IsVisible);
        Assert.True(CardButton(open, "NextButton").IsFocused);
        Assert.Equal("Empezar el recorrido", CardButton(open, "NextButton").Content);
        Assert.False(CardButton(open, "BackButton").IsVisible);
        Assert.Equal(0, tour.Light.Width);

        var seen = new List<string?>();
        while (tour.IsRunning && seen.Count < 20)
        {
            var step = tour.Step!;
            seen.Add(step.Target);
            if (step.Target is not null)
            {
                Assert.True(tour.Light is { Width: > 0, Height: > 0 }, step.Title);
                var card = tour.FindControl<Border>("Card")!;
                var at = new Rect(Canvas.GetLeft(card), Canvas.GetTop(card), card.Bounds.Width, card.Bounds.Height);
                Assert.True(new Rect(tour.Bounds.Size).Contains(at), step.Title + " " + at);
            }

            Press(open, PhysicalKey.ArrowRight);
            Settle();
        }

        Assert.Equal(WelcomeTour.Steps.Select(s => s.Target), seen);
        Assert.False(tour.IsVisible);
        Assert.Equal(before, ViewOf(open));
    }

    [AvaloniaFact]
    public void While_the_tour_is_on_the_keys_move_it_and_reach_nothing_behind()
    {
        var (open, _) = TourWindow();
        using var _open = open;
        open.Window.StartWelcomeTour();
        Settle();
        var tour = TourOf(open);

        // Enter is the focused button's, Right and Left move.
        Press(open, PhysicalKey.Enter);
        Assert.Equal("1 de 9", CardText(open, "StepCount"));
        Press(open, PhysicalKey.ArrowRight);
        Assert.Equal("2 de 9", CardText(open, "StepCount"));
        Press(open, PhysicalKey.ArrowLeft);
        Assert.Equal("1 de 9", CardText(open, "StepCount"));

        // F1 is Black behind the tour: it must not get there.
        Press(open, PhysicalKey.F1);
        Assert.False(open.Vm.IsBlackActive);

        // On «Atrás», Enter goes back.
        Press(open, PhysicalKey.ArrowRight);
        Assert.True(CardButton(open, "BackButton").Focus());
        Press(open, PhysicalKey.Enter);
        Assert.Equal("1 de 9", CardText(open, "StepCount"));

        Press(open, PhysicalKey.Escape);
        Assert.False(tour.IsRunning);

        // The shortcuts of the window are back.
        open.Window.Focus();
        Press(open, PhysicalKey.F1);
        Assert.True(open.Vm.IsBlackActive);
    }

    [AvaloniaFact]
    public void Each_tutorial_goes_step_by_step_opening_what_it_talks_about()
    {
        var (open, asked) = TourWindow();
        using var _open = open;
        var before = ViewOf(open);
        var tour = TourOf(open);

        foreach (var tutorial in open.Vm.LoadTutorials())
        {
            asked.Clear();
            open.Window.StartTutorial(tutorial);
            Settle();
            var steps = open.Vm.StepsOfTutorial(tutorial);
            for (var i = 0; i < steps.Count; i++)
            {
                var step = steps[i];
                var where = $"{tutorial.Id} paso {i + 1} «{step.Title}»";
                Assert.True(tour.IsRunning, where);
                // Equal, not the same object: on a Mac each asking rewords the steps anew.
                Assert.Equal(step, tour.Step);
                Assert.Equal($"{i + 1} de {steps.Count}", CardText(open, "StepCount"));

                if (step.Target is { } target)
                {
                    var element = open.Window.FindTourPart(target);
                    Assert.True(element is { IsEffectivelyVisible: true }, where + ": no se ve " + target);
                    Assert.True(tour.Light is { Width: > 0, Height: > 0 }, where + ": sin luz");
                }

                CheckOpened(open, step, asked, where);
                if (step.Picture is not null)
                    Assert.NotNull(tour.FindControl<ContentControl>("PictureHost")!.Content);

                Press(open, PhysicalKey.ArrowRight);
                Settle();
            }

            Assert.False(tour.IsRunning, tutorial.Id);
            Assert.Equal(default, open.Window.TourOpened);
            Assert.Null(open.Window.TourWindow);
            Assert.Equal(before, ViewOf(open));
        }
    }

    private static void CheckOpened(OpenWindow open, TourStep step, List<string> asked, string where)
    {
        var (menu, context, popup) = open.Window.TourOpened;
        if (step.Open is not { } action)
        {
            Assert.True(menu is null && context is null && popup is null && open.Window.TourWindow is null, where);
            return;
        }

        if (TourActions.TryGetWindow(action, out var id))
        {
            Assert.Contains(id, asked);
            if (id is TourActions.Broadcast or TourActions.Remote)
            {
                Assert.Null(open.Window.TourWindow);
                return;
            }

            var window = open.Window.TourWindow;
            Assert.True(window is { IsVisible: true }, where + ": sin ventana");
            if (step.Highlight is { } name)
            {
                Assert.True(MainWindow.ElementNamed(window!, name) is not null, where + ": no está " + name);
                Assert.True(open.Window.TourFrame is not null, where + ": sin marco");
                Assert.Equal(name, ((Control)open.Window.TourFrame!.Target!).Name);
            }
        }
        else if (action.StartsWith(TourActions.MenuPrefix, StringComparison.Ordinal))
        {
            Assert.True(menu is { IsSubMenuOpen: true }, where + ": menú cerrado");
        }
        else if (action.StartsWith(TourActions.ToolTabPrefix, StringComparison.Ordinal))
        {
            TourActions.TryGetElementName(action, out var tab);
            Assert.True(open.Named<RadioButton>(tab).IsChecked, where);
        }
        else if (action == TourActions.AddMenu)
        {
            Assert.True(context is { IsOpen: true }, where + ": menú cerrado");
        }
        else if (action == TourActions.BibleHistory)
        {
            Assert.True(popup is { IsOpen: true }, where + ": historial cerrado");
        }
    }

    [AvaloniaFact]
    public void The_windows_of_the_phone_and_of_OBS_are_asked_for_without_opening_a_port()
    {
        var (open, asked) = TourWindow();
        using var _open = open;
        var named = open.Vm.LoadTutorials()
            .Where(t => t.Steps.Any(s => s.Open is "ventana:obs" or "ventana:celular"))
            .ToList();
        Assert.Equal(2, named.Count);

        foreach (var tutorial in named)
        {
            open.Window.StartTutorial(tutorial);
            for (var i = 0; i < tutorial.Steps.Count; i++)
            {
                Settle();
                Press(open, PhysicalKey.ArrowRight);
            }
        }

        Assert.Contains(TourActions.Broadcast, asked);
        Assert.Contains(TourActions.Remote, asked);
    }

    [AvaloniaFact]
    public void The_next_button_answers_the_mouse_with_a_menu_a_list_or_the_history_open()
    {
        var (open, _) = TourWindow();
        using var _open = open;
        TourStep[] steps =
        [
            new(null, "Uno", "uno", TourActions.AddMenu),
            new(null, "Dos", "dos", TourActions.BibleHistory),
            new("MenuBroadcast", "Tres", "tres", "menu:MenuBroadcast"),
            new(null, "Cuatro", "cuatro"),
        ];
        open.Window.StartTutorial(new Tutorial("prueba", "Prueba", "prueba", "·", 1, steps));
        Settle();

        foreach (var next in new[] { "Dos", "Tres", "Cuatro" })
        {
            Click(open, CardButton(open, "NextButton"));
            Settle();
            Assert.Equal(next, CardText(open, "TitleText"));
        }

        Click(open, CardButton(open, "SkipButton"));
        Assert.True(TourOf(open).IsRunning); // the last step has no «Salir»
        Click(open, CardButton(open, "NextButton"));
        Assert.False(TourOf(open).IsRunning);
    }

    [AvaloniaFact]
    public void What_was_folded_opens_for_a_tutorial_and_folds_again()
    {
        var (open, _) = TourWindow();
        using var _open = open;
        open.Choose(MenuRequest.ToolsCollapsed);
        open.Choose(MenuRequest.MediaCollapsed);
        open.Choose(MenuRequest.LeftRail);
        var before = ViewOf(open);
        TourStep[] steps =
        [
            new("QuickTextBox", "Uno", "uno", "herramienta:TabQuick"),
            new("MediaDiceButton", "Dos", "dos"),
            new("SongsList", "Tres", "tres"),
        ];

        open.Window.StartTutorial(new Tutorial("prueba", "Prueba", "prueba", "·", 1, steps));
        foreach (var step in steps)
        {
            Settle();
            Assert.True(open.Window.FindTourPart(step.Target!) is { IsEffectivelyVisible: true }, step.Title);
            Assert.True(TourOf(open).Light.Width > 0, step.Title);
            Press(open, PhysicalKey.ArrowRight);
        }

        Settle();
        Assert.Equal(before, ViewOf(open));
    }

    [AvaloniaFact]
    public void Ayuda_lists_the_tutorials_and_a_row_starts_its_own()
    {
        var (open, _) = TourWindow();
        using var _open = open;
        var help = open.Menu.FindControl<MenuItem>("HelpMenu")!;

        help.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(MenuItem.SubmenuOpenedEvent, help));
        Dispatcher.UIThread.RunJobs();

        var rows = open.Menu.Tutorials.Items.OfType<MenuItem>().ToList();
        var tutorials = open.Vm.LoadTutorials();
        Assert.Equal(tutorials.Count, rows.Count);
        Assert.Equal(tutorials[2].Summary, ToolTip.GetTip(rows[2]));

        rows[2].RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(MenuItem.ClickEvent));
        Settle();

        Assert.Equal(tutorials[2].Steps[0].Title, CardText(open, "TitleText"));
        Assert.Equal("Salir del tutorial", CardButton(open, "SkipButton").Content);
        Click(open, CardButton(open, "SkipButton"));
        Assert.False(TourOf(open).IsRunning);
    }
}
