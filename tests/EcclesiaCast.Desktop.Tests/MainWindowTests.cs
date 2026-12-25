using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.Threading;
using EcclesiaCast.Desktop.Controls;
using EcclesiaCast.Desktop.Platform;
using EcclesiaCast.Desktop.Services;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;
using EcclesiaCast.ScreenSamples;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>
/// The operator's window of the Mac (batch 19) over the sample program: the
/// rows of Ver move the blocks as MainLayout says and are remembered, and
/// «Volver al diseño original» puts everything back. Shown in memory only.
/// </summary>
[Collection("Programa")]
public sealed partial class MainWindowTests
{
    /// <summary>The window over the sample, shown in memory; dispose it to close it.</summary>
    internal sealed class OpenWindow : IDisposable
    {
        private readonly IDisposable? _command;

        /// <param name="mac">
        /// Behave as on a Mac: ⌘ is the command key, the system is the Mac's and
        /// the texts say what that keyboard has (the window is made while it lasts).
        /// </param>
        public OpenWindow(
            bool split = false, bool video = false, bool songs = true, AvaloniaKeyboardState? keyboard = null,
            IPlatformInfo? platform = null, bool mac = false, string? hiddenFeature = null,
            Action<MainWindowSettings>? saved = null, IQrAnnouncementDialog? qr = null,
            Presentation.Services.IMediaInspector? inspector = null)
        {
            if (mac)
            {
                keyboard ??= new AvaloniaKeyboardState(Avalonia.Input.KeyModifiers.Meta);
                platform ??= new MacLikePlatform();
            }

            if (keyboard?.Command == Avalonia.Input.KeyModifiers.Meta)
                _command = CommandKey.Simulate(Avalonia.Input.KeyModifiers.Meta);
            Sample = new MainWindowSamples(songs);
            // What a service before left in the settings (the window reads it when it is made).
            saved?.Invoke(Sample.WindowSettings);
            if (hiddenFeature is not null)
                Sample.TurnOn(hiddenFeature);
            if (qr is not null)
                Sample.QrDialog = qr;
            if (inspector is not null)
                Sample.MediaInspector = inspector;
            Vm = Sample.Build(split, keyboard, platform);
            // As where there is no browser: a test never turns the server of
            // the stream on (it would listen on the network of this computer).
            Vm.HasBroadcastView = false;
            if (video)
                MainWindowSamples.PlayVideo(Vm);
            Settings = Sample.WindowSettings;
            UiMode = new UiModeChoice(() => Settings, _ => { });
            Window = new MainWindow { DataContext = Vm };
            Window.AttachLayoutPersistence(Settings, UiMode);
            keyboard?.Track(Window);
            Window.Show();
            Dispatcher.UIThread.RunJobs();
        }

        public MainWindowSamples Sample { get; }

        public MainViewModel Vm { get; }

        public MainWindowSettings Settings { get; }

        public UiModeChoice UiMode { get; }

        public MainWindow Window { get; }

        public T Named<T>(string name) where T : Control =>
            Window.FindControl<T>(name) ?? throw new InvalidOperationException(name + " is not in the window");

        public MainMenu Menu => Named<MainMenu>("OperatorMenu");

        public void Choose(MenuRequest row)
        {
            var item = Menu.Row(row) ?? throw new InvalidOperationException(row + " is not in the menu");
            item.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            Dispatcher.UIThread.RunJobs();
        }

        public void OpenViewMenu()
        {
            var view = Menu.FindControl<MenuItem>("ViewMenu")!;
            view.RaiseEvent(new RoutedEventArgs(MenuItem.SubmenuOpenedEvent, view));
        }

        public void Dispose()
        {
            Window.Close();
            // With dialogs attached the close waits for its question in the queue.
            Dispatcher.UIThread.RunJobs();
            // The mode for slow computers is one for the whole process: a test
            // that turned it on would leave the tests after it without blur or
            // fades (the pictures of the bench changed with the order).
            PerformanceMode.Set(false);
            Sample.Dispose();
            _command?.Dispose();
        }
    }

    [AvaloniaFact]
    public void The_rows_of_view_move_the_blocks_and_are_remembered()
    {
        using var open = new OpenWindow();

        open.Choose(MenuRequest.LibraryRight);
        open.Choose(MenuRequest.MediaTop);
        open.Choose(MenuRequest.SplitOutput);
        open.Choose(MenuRequest.LiveBottom);

        Assert.Equal(4, Grid.GetColumn(open.Named<Grid>("LeftPanel")));
        Assert.Equal(0, Grid.GetColumn(open.Named<Grid>("RightPanel")));
        Assert.Equal(0, Grid.GetRow(open.Named<Border>("MediaPanel")));
        Assert.Equal(2, Grid.GetColumn(open.Named<Border>("MediaPanel")));
        Assert.False(open.Vm.IsOutputMerged);
        Assert.Equal(2, Grid.GetRow(open.Named<Border>("LivePanel")));
        Assert.Equal(0, Grid.GetRow(open.Named<Border>("PreviewPanel")));

        Assert.True(open.Settings.ReadFlag(MainWindowSettings.MirroredKey));
        Assert.True(open.Settings.ReadFlag(MainWindowSettings.MediaTopKey));
        Assert.True(open.Settings.ReadFlag(MainWindowSettings.OutputSplitKey));
        Assert.True(open.Settings.ReadFlag(MainWindowSettings.LiveBottomKey));

        // Ticked as they are when the menu opens.
        open.OpenViewMenu();
        Assert.True(open.Menu.Row(MenuRequest.LibraryRight)!.IsChecked);
        Assert.False(open.Menu.Row(MenuRequest.PlaylistTop)!.IsChecked);
        Assert.True(open.Menu.Row(MenuRequest.LiveBottom)!.IsEnabled);

        // One box again: «LIVE abajo» is there but switched off.
        open.Choose(MenuRequest.SplitOutput);
        open.OpenViewMenu();
        Assert.False(open.Menu.Row(MenuRequest.LiveBottom)!.IsEnabled);
        Assert.True(open.Vm.IsOutputMerged);
    }

    [AvaloniaFact]
    public void The_folds_and_the_rail_hide_their_blocks()
    {
        using var open = new OpenWindow();

        open.Choose(MenuRequest.LibraryCollapsed);
        open.Choose(MenuRequest.MediaCollapsed);
        open.Choose(MenuRequest.ToolsCollapsed);

        Assert.False(open.Named<Panel>("LibraryBody").IsVisible);
        Assert.Equal("▸", open.Named<Button>("LibraryCollapseButton").Content);
        Assert.False(open.Named<MediaBar>("MediaBody").IsVisible);
        Assert.Equal("▸  MEDIOS", open.Named<TextBlock>("MediaTitle").Text);
        Assert.False(open.Named<Panel>("ToolsBody").IsVisible);

        open.Choose(MenuRequest.LeftRail);
        Assert.False(open.Named<Grid>("LeftPanel").IsVisible);
        Assert.True(open.Named<Border>("LeftRail").IsVisible);
        Assert.Equal(MainLayout.RailWidth, open.Named<Grid>("MainArea").ColumnDefinitions[0].Width.Value);
    }

    [AvaloniaFact]
    public void Going_back_to_the_original_layout_undoes_everything_and_the_advanced_mode()
    {
        using var open = new OpenWindow();
        open.UiMode.Set(true);
        open.Choose(MenuRequest.LibraryRight);
        open.Choose(MenuRequest.PlaylistCollapsed);

        open.Choose(MenuRequest.ResetLayout);

        Assert.Equal(0, Grid.GetColumn(open.Named<Grid>("LeftPanel")));
        Assert.True(open.Named<Panel>("PlaylistBody").IsVisible);
        Assert.False(open.Settings.ReadFlag(MainWindowSettings.MirroredKey));
        Assert.False(open.UiMode.IsAdvanced);
    }

    [AvaloniaFact]
    public void The_status_bar_says_what_the_view_model_says()
    {
        using var open = new OpenWindow();

        open.Vm.StatusText = "Listo";
        Dispatcher.UIThread.RunJobs();

        Assert.Equal("Listo", open.Named<TextBlock>("StatusLine").Text);
    }
}
