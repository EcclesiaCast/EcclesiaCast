using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;
using EcclesiaCast.Presentation.Strings;

namespace EcclesiaCast.Desktop.Views;

/// <summary>
/// Runs a long copy (saving or restoring a library with its videos) away
/// from the window, with a bar that says how far along it is and a way out,
/// as WPF's BackupProgressWindow. Closes by itself when the work ends;
/// <see cref="Error"/> says if it failed. The close button cancels too, and
/// the window waits for the work to stop before closing: what was half
/// written is taken away by the work itself (LibraryPackage, LibraryMerge).
/// </summary>
public sealed partial class BackupProgressWindow : Window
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
        Opened += async (_, _) => await RunAsync();
        Closing += Window_Closing;
    }

    /// <summary>True when the work finished.</summary>
    public bool Finished { get; private set; }

    /// <summary>What went wrong, when it did not finish; null on success or when cancelled.</summary>
    public Exception? Error { get; private set; }

    /// <summary>True when the operator stopped it.</summary>
    public bool Cancelled { get; private set; }

    /// <summary>The bar and the number under the heading, for a fraction of the work done.</summary>
    internal void ShowProgress(double fraction)
    {
        if (_cancellation.IsCancellationRequested)
            return;
        Bar.IsIndeterminate = false;
        Bar.Value = fraction * 100;
        StatusText.Text = $"{Math.Round(fraction * 100):0} %";
    }

    /// <summary>Runs the work; the window closes when it ends.</summary>
    internal async Task RunAsync()
    {
        var progress = new Progress<double>(fraction => Dispatcher.UIThread.Post(() => ShowProgress(fraction)));
        try
        {
            await Task.Run(() => _work(progress, _cancellation.Token));
            Finished = true;
        }
        catch (OperationCanceledException)
        {
            Cancelled = true;
        }
        catch (Exception ex)
        {
            Error = ex;
        }

        _running = false;
        Close();
    }

    internal void Cancel()
    {
        StatusText.Text = Textos.Copias_Progreso_Cancelando;
        CancelButton.IsEnabled = false;
        _cancellation.Cancel();
    }

    private void Cancel_Click(object? sender, RoutedEventArgs e) => Cancel();

    private void Window_Closing(object? sender, WindowClosingEventArgs e)
    {
        if (!_running)
            return;
        e.Cancel = true;
        Cancel();
    }
}
