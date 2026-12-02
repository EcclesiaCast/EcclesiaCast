using EcclesiaCast.App.Views;
using EcclesiaCast.Core.Media;

namespace EcclesiaCast.App.Services;

public sealed class CountdownDialogService : ICountdownDialog
{
    public CountdownChoice? Show(
        CountdownSettings settings,
        bool isRunning,
        IReadOnlyList<(string Tab, bool TabOnTop, IReadOnlyList<(MediaItem Media, bool OnTop)> Items)> backgrounds)
    {
        var window = new CountdownWindow(settings, isRunning, backgrounds)
        {
            Owner = System.Windows.Application.Current.MainWindow,
        };

        if (window.ShowDialog() != true)
            return null;

        return new CountdownChoice(window.Result, window.Settings, window.StopRequested, window.KeepTime);
    }
}
