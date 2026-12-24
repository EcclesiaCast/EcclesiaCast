using System.ComponentModel;
using Avalonia.Input;
using Avalonia.Threading;
using EcclesiaCast.Desktop.Controls;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Views;

/// <summary>
/// The web panel over the slide grid («Panel web» in App/MainWindow.xaml.cs).
/// It only exists where the system brings a browser; on a Mac nothing calls
/// <see cref="AttachWebBrowser"/> with one.
/// </summary>
public sealed partial class MainWindow
{
    /// <summary>The web panel, or null where there is no browser.</summary>
    internal WebPanel? WebPanelView { get; private set; }

    public void AttachWebBrowser(IWebBrowserFactory? browser)
    {
        if (browser is null || WebPanelView is not null || _vm is not { } vm)
            return;

        PreviewBroadcast.Factory = browser;
        var panel = new WebPanel(browser);
        WebPanelView = panel;
        CenterPanel.Children.Add(panel);
        vm.WebHost = panel;
        panel.KeyboardFocusChanged += (_, _) => SyncShortcutsWithWebFocus();
        panel.PageKeyPressed += OnWebPageKey;
        SyncWebPanel(vm);

        void Changed(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName is nameof(MainViewModel.IsWebPanelOpen) or nameof(MainViewModel.IsWebLive))
                SyncWebPanel(vm);
        }

        vm.PropertyChanged += Changed;
        Closed += (_, _) =>
        {
            vm.PropertyChanged -= Changed;
            vm.WebHost = null;
            // Its processes go away with the window, not with the program.
            panel.Shut();
        };
    }

    /// <summary>
    /// Open: shown. Closed but projected live: still there, invisible, so the
    /// page goes on moving on the screen. Closed and not live: a browser
    /// nobody sees does not keep drawing. The grid behind stays, under it.
    /// </summary>
    private void SyncWebPanel(MainViewModel vm) =>
        WebPanelView?.SetState(vm.IsWebPanelOpen, keepAlive: vm.IsWebLive);

    /// <summary>True while the keyboard belongs to the web page or its boxes: nothing of this window reacts to it.</summary>
    private bool WebHasKeyboard => WebPanelView?.HasKeyboardInside == true;

    private List<KeyBinding>? _keysOfThePage;

    /// <summary>
    /// While the web page (or a box of its bar) is typed in, the window's keys
    /// are taken away: Esc and Ctrl+K/F are the page's. F1 to F4 stay: they
    /// are the emergency keys (black, clear, logo). Avalonia runs the window's
    /// keys before any control sees them, so it can't be left to the boxes.
    /// </summary>
    private void SyncShortcutsWithWebFocus()
    {
        // With the tour on, every key is the tour's (MainWindow.Tour.cs).
        if (_keysPutAway is not null || WebHasKeyboard == _keysOfThePage is not null)
            return;

        if (_keysOfThePage is not null)
        {
            GiveShortcutsBack();
            return;
        }

        _keysOfThePage = [.. KeyBindings];
        KeyBindings.Clear();
        KeyBindings.AddRange(_keysOfThePage.Where(IsEmergencyKey));
    }

    private void GiveShortcutsBack()
    {
        if (_keysOfThePage is not { } away)
            return;

        _keysOfThePage = null;
        KeyBindings.Clear();
        KeyBindings.AddRange(away);
    }

    private static bool IsEmergencyKey(KeyBinding binding) =>
        binding.Gesture is { KeyModifiers: KeyModifiers.None, Key: Key.F1 or Key.F2 or Key.F3 or Key.F4 };

    /// <summary>
    /// A key pressed with the page typing never reaches this window: the
    /// browser offers it first. F1 to F4 are kept, and Alt+F4 closes the
    /// program as always.
    /// </summary>
    private void OnWebPageKey(object? sender, WebKeyPressed key)
    {
        const int f1 = 0x70, f4 = 0x73;
        if (key.VirtualKey == f4 && key is { Alt: true, Control: false, Shift: false })
        {
            key.Handled = true;
            // Not in the middle of the browser's own call.
            Dispatcher.UIThread.Post(Close);
            return;
        }

        if (key.VirtualKey is < f1 or > f4 || key.Alt || key.Control || key.Shift || _vm is not { } vm)
            return;

        key.Handled = true;
        System.Windows.Input.ICommand command = (key.VirtualKey - f1) switch
        {
            0 => vm.ToggleBlackCommand,
            1 => vm.ToggleClearCommand,
            2 => vm.ToggleLogoCommand,
            _ => vm.ClearBackgroundCommand,
        };
        if (command.CanExecute(null))
            command.Execute(null);
    }
}
