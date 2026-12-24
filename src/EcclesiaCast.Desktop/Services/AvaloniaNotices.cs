using Avalonia.Controls;
using Avalonia.Threading;
using EcclesiaCast.Desktop.Views;

namespace EcclesiaCast.Desktop.Services;

/// <summary>Notices and questions in Avalonia, waiting for the answer like the WPF ones.</summary>
public sealed class AvaloniaNotices(Action<NoticeKind>? sound = null) : INotices
{
    /// <summary>
    /// The sound of the system this runs on: the one handed over (Windows), or
    /// the Mac's alert. Null where neither is there (the tests).
    /// </summary>
    internal static Action<NoticeKind>? SoundFor(Action<NoticeKind>? handed)
    {
        if (handed is not null)
            return handed;
        if (OperatingSystem.IsMacOS())
            return _ =>
            {
                if (OperatingSystem.IsMacOS())
                    EcclesiaCast.Platform.Mac.MacSounds.Alert();
            };
        return null;
    }

    /// <summary>A computer with no sound, or one that fails, still shows the notice.</summary>
    internal void Sound(NoticeKind kind)
    {
        try
        {
            sound?.Invoke(kind);
        }
        catch (Exception ex)
        {
            Serilog.Log.Debug(ex, "No sonó el aviso");
        }
    }

    public int Ask(string message, string? title, NoticeKind kind, IReadOnlyList<string> buttons,
        int defaultIndex, int cancelIndex, bool destructive)
    {
        if (Avalonia.Application.Current is null)
            return -1;
        if (!Dispatcher.UIThread.CheckAccess())
            return Dispatcher.UIThread.Invoke(() => Ask(message, title, kind, buttons, defaultIndex, cancelIndex, destructive));

        var window = new NoticeWindow(message, title, kind, buttons, defaultIndex, cancelIndex, destructive);
        // Start-up notices have no window to sit on yet: nothing may cover them.
        if (Modal.Owner is null)
            window.Topmost = true;
        Sound(kind);
        Modal.Run(window);
        return window.Chosen;
    }
}
