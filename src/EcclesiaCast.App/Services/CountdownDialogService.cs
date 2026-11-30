using EcclesiaCast.App.Views;

namespace EcclesiaCast.App.Services;

public sealed class CountdownDialogService : ICountdownDialog
{
    public CountdownChoice? Show(
        CountdownSettings settings, bool isRunning, bool onStream, Action<bool> onStreamChanged)
    {
        var window = new CountdownWindow(settings, isRunning, onStream, onStreamChanged)
        {
            Owner = System.Windows.Application.Current.MainWindow,
        };

        if (window.ShowDialog() != true)
            return null;

        return new CountdownChoice(window.Result, window.Settings, window.StopRequested);
    }
}
