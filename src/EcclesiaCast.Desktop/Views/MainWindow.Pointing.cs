using Avalonia;
using Avalonia.Input;

namespace EcclesiaCast.Desktop.Views;

/// <summary>
/// Highlighting by pointing at the words on the Live preview, as in WPF
/// (LiveView_PreviewMouse…): a click takes the word, a drag the phrase, and
/// only that appearance is marked. With Shift the mark joins the earlier ones;
/// pointing at what is already highlighted takes it off again. While the
/// button is down the swept words show as selected on the preview only; the
/// screen waits for the release. What the mark does is MainViewModel's
/// (MarkOnLive).
/// </summary>
public sealed partial class MainWindow
{
    private Point? _liveHighlightStart;

    private void AttachLivePointing()
    {
        LiveFrame.PointerPressed += OnLivePressed;
        LiveFrame.PointerMoved += OnLiveMoved;
        LiveFrame.PointerReleased += OnLiveReleased;
        // Another window took the mouse in the middle of a drag: nothing is marked.
        LiveFrame.PointerCaptureLost += (_, _) =>
        {
            _liveHighlightStart = null;
            LiveView.SlideView.ClearSelection();
        };
    }

    private void OnLivePressed(object? sender, PointerPressedEventArgs e)
    {
        if (!e.GetCurrentPoint(LiveFrame).Properties.IsLeftButtonPressed)
            return;

        _liveHighlightStart = e.GetPosition(LiveView.SlideView);
        e.Pointer.Capture(LiveFrame);
        e.Handled = true;
    }

    private void OnLiveMoved(object? sender, PointerEventArgs e)
    {
        if (_liveHighlightStart is { } start && e.GetCurrentPoint(LiveFrame).Properties.IsLeftButtonPressed)
            LiveView.SlideView.ShowSelection(start, e.GetPosition(LiveView.SlideView));
    }

    private void OnLiveReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (e.InitialPressMouseButton != MouseButton.Left || _liveHighlightStart is not { } start)
            return;

        // Forgotten before letting go of the mouse, which also tells it was lost.
        _liveHighlightStart = null;
        var end = e.GetPosition(LiveView.SlideView);
        var shift = (e.KeyModifiers & KeyModifiers.Shift) != 0;
        e.Pointer.Capture(null);
        LiveView.SlideView.ClearSelection();

        if (_vm is not { } vm || LiveView.SlideView.PhraseBetween(start, end) is not { } mark)
            return;

        vm.MarkOnLive(mark, addToOthers: shift);
        e.Handled = true;
    }
}
