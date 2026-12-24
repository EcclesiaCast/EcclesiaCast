using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.Threading;
using EcclesiaCast.Desktop.Controls;
using EcclesiaCast.Desktop.Services;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>
/// The rows of the menu that WPF's window does in its own code (batch 19b):
/// each asks for the same thing as there. First with a stand-in that only
/// writes down what was asked, then over the real program, where each row
/// opens its real window (closed again at once, nothing waits for anyone).
/// </summary>
public sealed partial class MainWindowTests
{
    /// <summary>Writes down what the window asked for; opens nothing.</summary>
    internal sealed class RecordingDialogs : IMainWindowDialogs
    {
        public List<string> Asked { get; } = [];

        public void ShowSettings() => Asked.Add("Ajustes");

        public void ShowPixabay() => Asked.Add("Pixabay");

        public void ShowMultiview() => Asked.Add("Multivista");

        public void ShowListening() => Asked.Add("Seguir la canción");

        public void ShowAbout() => Asked.Add("Acerca de");

        public void ShowMissingOnMac() => Asked.Add("Qué falta");

        public void ShowTransitions() => Asked.Add("Transiciones");

        public void ShowFeedback() => Asked.Add("Comentarios");

        /// <summary>What the operator chooses in the colour or gradient picker.</summary>
        public Core.Themes.BackgroundFill? Chosen { get; set; }

        public Core.Themes.BackgroundFill? PickFill(string forWhat, Core.Themes.BackgroundFill? current, string? textColor)
        {
            Asked.Add($"Fondo de {forWhat}");
            return Chosen;
        }

        public void OpenUrl(string url) => Asked.Add(url);

        /// <summary>What happens while the question of the closing is up (the operator's answer).</summary>
        public Action? WhileAsking { get; set; }

        public void AskOnClosing()
        {
            Asked.Add("Al cerrar");
            WhileAsking?.Invoke();
        }
    }

    /// <summary>
    /// The question before closing is asked from inside Closing in WPF; here
    /// the window holds the close, asks and then closes (batch 19b).
    /// </summary>
    [AvaloniaFact]
    public void Closing_waits_for_the_question_asks_once_and_then_closes()
    {
        using var open = new OpenWindow();
        var dialogs = new RecordingDialogs();
        open.Window.AttachDialogs(dialogs);
        var closed = false;
        open.Window.Closed += (_, _) => closed = true;
        var openWhileAsking = false;
        dialogs.WhileAsking = () =>
        {
            // A second «Salir» (or the window's ✕) while the question is up.
            open.Choose(MenuRequest.Exit);
            open.Window.Close();
            openWhileAsking = open.Window.IsVisible && !closed;
        };

        open.Choose(MenuRequest.Exit);

        Assert.True(openWhileAsking);
        Assert.Equal(new[] { "Al cerrar" }, dialogs.Asked);
        Assert.True(closed);
    }

    [AvaloniaFact]
    public void Closing_is_held_until_the_question_comes_out_of_the_queue()
    {
        using var open = new OpenWindow();
        var dialogs = new RecordingDialogs();
        open.Window.AttachDialogs(dialogs);

        open.Window.Close();

        Assert.True(open.Window.IsVisible);
        Assert.Empty(dialogs.Asked);

        Dispatcher.UIThread.RunJobs();

        Assert.False(open.Window.IsVisible);
        Assert.Equal(new[] { "Al cerrar" }, dialogs.Asked);
    }

    [AvaloniaFact]
    public void Each_row_the_window_handles_asks_for_its_window()
    {
        using var open = new OpenWindow();
        var dialogs = new RecordingDialogs();
        open.Window.AttachDialogs(dialogs);

        open.Choose(MenuRequest.Settings);
        open.Choose(MenuRequest.Pixabay);
        open.Choose(MenuRequest.Transitions);
        open.Choose(MenuRequest.Feedback);
        open.Choose(MenuRequest.About);
        open.Choose(MenuRequest.MissingOnMac);
        open.Choose(MenuRequest.Guide);

        Assert.Equal(
            new[] { "Ajustes", "Pixabay", "Transiciones", "Comentarios", "Acerca de", "Qué falta", AppInfo.GuideUrl },
            dialogs.Asked);
    }

    [AvaloniaFact]
    public void Colaborar_shows_as_in_Windows_and_opens_its_page()
    {
        using var open = new OpenWindow();
        var dialogs = new RecordingDialogs();
        open.Window.AttachDialogs(dialogs);

        // WPF shows the row whenever there is a page (HasDonateUrl).
        Assert.Equal(AppInfo.HasDonateUrl, open.Menu.Donate.IsVisible);

        open.Choose(MenuRequest.Donate);

        Assert.Equal(AppInfo.HasDonateUrl ? new[] { AppInfo.DonateUrl } : [], dialogs.Asked);
    }

    [AvaloniaFact]
    public void The_two_layouts_are_chosen_and_ticked_from_the_menu()
    {
        using var open = new OpenWindow();

        open.Choose(MenuRequest.AdvancedMode);
        Assert.True(open.UiMode.IsAdvanced);
        Assert.True(open.Settings.ReadAdvancedUi());
        Assert.True(open.Menu.Row(MenuRequest.AdvancedMode)!.IsChecked);
        Assert.False(open.Menu.Row(MenuRequest.LearningMode)!.IsChecked);

        // Clicking the ticked one again does not untick both.
        open.Choose(MenuRequest.AdvancedMode);
        Assert.True(open.Menu.Row(MenuRequest.AdvancedMode)!.IsChecked);

        open.Choose(MenuRequest.LearningMode);
        Assert.False(open.UiMode.IsAdvanced);
        Assert.True(open.Menu.Row(MenuRequest.LearningMode)!.IsChecked);
        Assert.False(open.Menu.Row(MenuRequest.AdvancedMode)!.IsChecked);

        // And as they are when Ver opens.
        open.UiMode.Set(true);
        open.OpenViewMenu();
        Assert.True(open.Menu.Row(MenuRequest.AdvancedMode)!.IsChecked);
        Assert.False(open.Menu.Row(MenuRequest.LearningMode)!.IsChecked);
    }

    [AvaloniaFact]
    public void Restarting_the_sound_and_leaving_are_the_window_s()
    {
        using var open = new OpenWindow();
        var closed = false;
        open.Window.Closed += (_, _) => closed = true;

        open.Choose(MenuRequest.RestartSound);
        Assert.StartsWith("Sonido reiniciado", open.Vm.StatusText);

        // «Seguir la canción» has nothing to open on the Mac.
        open.Choose(MenuRequest.Listening);

        open.Choose(MenuRequest.Exit);
        Assert.True(closed);
    }

    [AvaloniaFact]
    public void The_phone_OBS_and_the_styles_of_the_stream_are_the_view_model_s_commands()
    {
        using var open = new OpenWindow();

        // Executing the first two would turn the server on (MainViewModel.StartRemote
        // makes its own): here it is only seen that the row carries the command.
        Assert.Same(open.Vm.OpenRemoteCommand, MenuRow(open, "Controlar desde el celular…").Command);
        Assert.Same(open.Vm.OpenBroadcastCommand, MenuRow(open, "Salida para OBS o vMix…").Command);
        Assert.Same(open.Vm.OpenBroadcastStylesCommand, MenuRow(open, "Estilos de la transmisión…").Command);
    }

    /// <summary>
    /// Over the real program (no server, no internet): each row opens the
    /// window of batches 15 to 18. A window that waits is closed as soon as it
    /// shows; Ajustes and Pixabay do not wait and are closed after.
    /// </summary>
    [AvaloniaFact]
    public void Over_the_real_program_each_row_opens_its_window()
    {
        using var program = new ProgramTests.TestProgram();
        var vm = program.Services.GetRequiredService<MainViewModel>();
        var window = new MainWindow { DataContext = vm };
        window.AttachLayoutPersistence(
            program.Services.GetRequiredService<MainWindowSettings>(),
            program.Services.GetRequiredService<UiModeChoice>());
        window.AttachDialogs(program.Services.GetRequiredService<IMainWindowDialogs>());
        window.Show();
        Dispatcher.UIThread.RunJobs();

        var opened = new List<Window>();
        using var watch = Window.WindowOpenedEvent.AddClassHandler<Window>((shown, _) =>
        {
            if (ReferenceEquals(shown, window))
                return;
            opened.Add(shown);
            // The ones that wait for the operator: closed from the queue, as a click would.
            Dispatcher.UIThread.Post(shown.Close);
        });

        try
        {
            var menu = window.FindControl<MainMenu>("OperatorMenu")!;
            void Choose(MenuRequest request) =>
                menu.Row(request)!.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));

            Choose(MenuRequest.Settings);
            Choose(MenuRequest.Pixabay);
            Choose(MenuRequest.Transitions);
            Choose(MenuRequest.About);
            Choose(MenuRequest.Feedback);
            vm.OpenBroadcastStylesCommand.Execute(null);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(
                new[]
                {
                    typeof(SettingsWindow), typeof(PixabayWindow), typeof(TransitionsWindow), typeof(AboutWindow),
                    typeof(FeedbackWindow), typeof(BroadcastStyleWindow),
                },
                opened.Select(w => w.GetType()));
            Assert.False(vm.IsRemoteRunning);
        }
        finally
        {
            foreach (var shown in opened)
                shown.Close();
            window.Close();
            Dispatcher.UIThread.RunJobs(); // the question of the closing, then the close
            Assert.False(window.IsVisible);
        }
    }

    private static MenuItem MenuRow(OpenWindow open, string header) =>
        open.Menu.GetLogicalDescendantsOfMenu().Single(row => header.Equals(row.Header));
}

internal static class MenuRows
{
    /// <summary>Every row of the menu, the ones inside closed menus too.</summary>
    public static IEnumerable<MenuItem> GetLogicalDescendantsOfMenu(this MainMenu menu) =>
        Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(menu).OfType<MenuItem>();
}
