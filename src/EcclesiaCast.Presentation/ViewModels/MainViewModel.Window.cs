using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EcclesiaCast.Core.Capture;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Presentation.Strings;

namespace EcclesiaCast.Presentation.ViewModels;

/// <summary>
/// Projecting another program's window (a PowerPoint, a video player, a
/// browser) live, with Windows' own window capture.
///
/// Like the live web page, what goes to the screen is a media item that is not
/// in the library (a negative id) whose picture is a feed, here the window
/// capture's own; anything else that takes the background
/// switches the capture off (see <see cref="OnIsWindowLiveChanged"/>).
/// </summary>
public sealed partial class MainViewModel
{
    private const string WindowCursorKey = "window.cursor";

    /// <summary>The id of the window shown live: there is only ever one.</summary>
    private const int WindowLiveId = -3_000_000;

    private IWindowCapture? _windowCapture;
    private bool _windowEventsHooked;

    /// <summary>The window capture. Made when first needed, so a program that never projects a window pays nothing.</summary>
    public IWindowCapture WindowCaptureService
    {
        get => _windowCapture ??= _newWindowCapture();
        set => _windowCapture = value;
    }

    /// <summary>Makes the window capture, the first time it is needed.</summary>
    private readonly Func<IWindowCapture> _newWindowCapture;

    /// <summary>The list of windows the operator picks from.</summary>
    public IWindowPickerDialog WindowPicker { get; set; }

    /// <summary>True while another program's window is on the screen in motion.</summary>
    [ObservableProperty]
    private bool _isWindowLive;

    /// <summary>Whatever takes the background from the window (or clears it) ends the capture: nothing is left drawing for nobody.</summary>
    partial void OnIsWindowLiveChanged(bool value)
    {
        if (!value)
            WindowCaptureService.Stop();
    }

    /// <summary>The «🖥 Ventana» button: choose a window and put it on the screen.</summary>
    [RelayCommand]
    private async Task OpenWindowPicker()
    {
        var capture = WindowCaptureService;
        if (!capture.IsSupported)
        {
            Notice.Show(
                Textos.Ventana_FaltaWindows,
                Textos.Ventana_NoPermiteTitulo);
            StatusText = Textos.Ventana_NoPermite;
            return;
        }

        var showCursor = _settings.Get(WindowCursorKey) == "1";
        var pick = WindowPicker.Pick(capture, showCursor);
        if (pick is null)
            return;

        if (pick.ShowCursor != showCursor)
            _settings.Set(WindowCursorKey, pick.ShowCursor ? "1" : "0");

        if (pick is { SaveToMedia: true, Window: { } toSave })
        {
            SaveWindowToMedia(toSave);
            return;
        }

        await ProjectWindowAsync(pick);
    }

    // ── Guardar la ventana como tarjeta ──────────────────────────

    /// <summary>
    /// A card in the current tab that names a window — its program and its
    /// title — and finds it again when it is clicked: a window is not a file
    /// and a handle dies with it, so what is kept is how to look for it.
    /// </summary>
    private void SaveWindowToMedia(RawWindow window)
    {
        var tab = SelectedMediaTab;
        var path = WindowTarget.Format(window.ProcessName, window.Title);
        if (_allMedia.Any(m => m.Type == MediaType.Window && m.Path == path
                               && string.Equals(m.Category, tab, StringComparison.OrdinalIgnoreCase)))
        {
            StatusText = string.Format(Textos.Ventana_YaEsta, FactoryNames.Tab(tab));
            return;
        }

        NoteAction(string.Format(Textos.Ventana_Accion_Guardar, window.Title));
        _media.Add(new MediaItem
        {
            Name = window.Title,
            Path = path,
            Type = MediaType.Window,
            Category = tab,
            Scaling = MediaScaling.Fit,
            Behavior = MediaBehavior.Foreground,
            EndBehavior = VideoEndBehavior.Stop,
        });
        LoadMedia();
        StatusText = string.Format(Textos.Ventana_Guardada, window.Title, FactoryNames.Tab(tab));
    }

    /// <summary>
    /// A click (or the playlist) on a saved window: look for the open window it
    /// names and, if it is there, project it like one chosen from the list.
    /// </summary>
    private void ProjectSavedWindow(MediaItem saved)
    {
        if (!WindowCaptureService.IsSupported)
        {
            StatusText = Textos.Ventana_NoPermite;
            return;
        }

        if (!WindowTarget.TryParse(saved.Path, out var target)
            || WindowTarget.Best(WindowCaptureService.ListWindows(), target) is not { } window)
        {
            StatusText = string.Format(Textos.Ventana_NoEncontrada, saved.Name);
            return;
        }

        HookWindowEvents();
        NoteAction(string.Format(Textos.Ventana_Accion_ProyectarGuardada, saved.Name));
        if (!WindowCaptureService.Start(window, _settings.Get(WindowCursorKey) == "1", out var error))
        {
            DropDeadWindowCapture();
            StatusText = error ?? Textos.Ventana_NoSePudo;
            return;
        }

        // The card's own settings go to the screen, under the id of the one
        // window that can be live at a time.
        var live = saved.Clone();
        live.Id = WindowLiveId;
        ApplyBackgroundCore(live);
        LiveTitle = string.Format(Textos.Ventana_EnVivoTitulo, window.Title);
        StatusText = string.Format(Textos.Ventana_EnVivoEstado, window.Title);
    }

    /// <summary>
    /// A capture that failed to start may have stopped the one that was live
    /// (the video card gave up after the old one was freed): the screen is
    /// black then, so the window card and the «en vivo» title must go too.
    /// A refusal that left the old capture running changes nothing.
    /// </summary>
    private void DropDeadWindowCapture()
    {
        if (IsWindowLive && !WindowCaptureService.IsRunning)
            TakeBackgroundOff();
    }

    /// <summary>Frees the capture when the program closes (it holds the video card's resources).</summary>
    public void StopWindowCapture() => _windowCapture?.Stop();

    private async Task ProjectWindowAsync(WindowPick pick)
    {
        HookWindowEvents();
        var capture = WindowCaptureService;

        string title;
        string path;
        if (pick.Window is { } window)
        {
            NoteAction(string.Format(Textos.Ventana_Accion_Proyectar, window.Title));
            if (!capture.Start(window, pick.ShowCursor, out var error))
            {
                DropDeadWindowCapture();
                StatusText = error ?? Textos.Ventana_NoSePudo;
                return;
            }

            title = window.Title;
            path = WindowTarget.Format(window.ProcessName, window.Title);
        }
        else
        {
            NoteAction(Textos.Ventana_Accion_Selector);
            var (name, error) = await capture.StartFromPickerAsync(pick.ShowCursor);
            if (name is null)
            {
                // Cancelling the picker leaves the capture alone; a failure
                // after it stopped the old one.
                if (error is not null)
                {
                    DropDeadWindowCapture();
                    StatusText = error;
                }

                return;
            }

            title = name;
            // There is no program to look for again: this one lives only as long as the capture does.
            path = WindowTarget.Format("selector-de-windows", name);
        }

        ApplyBackgroundCore(new MediaItem
        {
            Id = WindowLiveId,
            Name = title,
            Path = path,
            Type = MediaType.Window,
            // A window is read, not decorated: all of it has to show, and over
            // the lyrics, like an announcement.
            Scaling = MediaScaling.Fit,
            Behavior = MediaBehavior.Foreground,
            EndBehavior = VideoEndBehavior.Stop,
        });
        LiveTitle = string.Format(Textos.Ventana_EnVivoTitulo, title);
        StatusText = string.Format(Textos.Ventana_EnVivoSacar, title);
    }

    private void HookWindowEvents()
    {
        if (_windowEventsHooked)
            return;

        _windowEventsHooked = true;
        var capture = WindowCaptureService;

        // The window was closed under the capture: the screen goes back to what was behind it.
        capture.Ended += (_, _) =>
        {
            if (!IsWindowLive)
                return;

            var name = _presentation.Background?.Name ?? Textos.Ventana_LaVentana;
            // Not F4: with the output off, nobody asked to turn it on.
            TakeBackgroundOff();
            StatusText = string.Format(Textos.Ventana_SeCerro, name);
        };

        // A minimized window stops sending pictures: the last one stays.
        capture.MinimizedChanged += (_, _) =>
        {
            if (!IsWindowLive)
                return;

            var name = _presentation.Background?.Name ?? Textos.Ventana_LaVentanaMayuscula;
            StatusText = capture.IsMinimized
                ? string.Format(Textos.Ventana_Minimizada, name)
                : string.Format(Textos.Ventana_Volvio, name);
        };
    }
}
