using System.ComponentModel;
using System.Windows;

namespace EcclesiaCast.App.Views;

/// <summary>
/// Runs a long copy (saving or restoring a library with its videos) away
/// from the window, with a bar that says how far along it is and a way out.
/// Closes by itself when the work ends; <see cref="Error"/> says if it failed.
/// </summary>
public partial class BackupProgressWindow : Window
{
    private readonly Action<IProgress<double>, CancellationToken> _work;
    private readonly CancellationTokenSource _cancellation = new();
    private bool _running = true;

    public BackupProgressWindow(string title, string heading, Action<IProgress<double>, CancellationToken> work)
    {
        InitializeComponent();
        Title = title;
        HeadingText.Text = heading;
        _work = work;
        Loaded += async (_, _) => await RunAsync();
    }

    /// <summary>What went wrong, when it did not finish; null on success or when cancelled.</summary>
    public Exception? Error { get; private set; }

    /// <summary>True when the operator stopped it.</summary>
    public bool Cancelled { get; private set; }

    /// <summary>
    /// Shows the window over the main one and waits. True when the work
    /// finished; false when it was cancelled or failed (see <see cref="Error"/>).
    /// </summary>
    public static bool Run(string title, string heading, Action<IProgress<double>, CancellationToken> work,
        out Exception? error)
    {
        var window = new BackupProgressWindow(title, heading, work);
        if (Application.Current?.MainWindow is { IsVisible: true } main)
            window.Owner = main;
        else
            window.WindowStartupLocation = WindowStartupLocation.CenterScreen;

        var finished = window.ShowDialog() == true;
        error = window.Error;
        return finished;
    }

    private async Task RunAsync()
    {
        var progress = new Progress<double>(fraction =>
        {
            Progress.IsIndeterminate = false;
            Progress.Value = fraction * 100;
            StatusText.Text = $"{Math.Round(fraction * 100):0} %";
        });

        bool ok;
        try
        {
            await Task.Run(() => _work(progress, _cancellation.Token));
            ok = true;
        }
        catch (OperationCanceledException)
        {
            Cancelled = true;
            ok = false;
        }
        catch (Exception ex)
        {
            Error = ex;
            ok = false;
        }

        _running = false;
        DialogResult = ok;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        StatusText.Text = "Cancelando…";
        _cancellation.Cancel();
    }

    /// <summary>The X cancels too, and the window waits for the work to stop before closing.</summary>
    protected override void OnClosing(CancelEventArgs e)
    {
        if (_running)
        {
            e.Cancel = true;
            Cancel_Click(this, new RoutedEventArgs());
        }

        base.OnClosing(e);
    }
}
