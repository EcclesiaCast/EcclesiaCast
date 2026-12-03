using System.ComponentModel;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Threading;
using EcclesiaCast.Desktop.Controls;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Views;

/// <summary>
/// The operator's window (App/MainWindow.xaml.cs in WPF). It decides nothing:
/// the commands and what is shown are MainViewModel's, where each block goes
/// is MainLayout's (MainWindow.Layout.cs). What is here only reads the
/// keyboard and the pointer and draws.
/// </summary>
public sealed partial class MainWindow : Window
{
    private MainWindowSettings? _settings;
    private UiModeChoice? _uiMode;
    private MainViewModel? _vm;

    public MainWindow()
    {
        InitializeComponent();
        OperatorMenu.Requested += OnMenuRequested;
        DataContextChanged += (_, _) => Attach(DataContext as MainViewModel);
    }

    private void Attach(MainViewModel? vm)
    {
        if (_vm is not null)
            _vm.PropertyChanged -= OnViewModelChanged;
        _vm = vm;
        LibraryBody.Children.Clear();
        if (vm is null)
            return;

        vm.IsOutputMerged = _layout.Plan().OutputMerged;
        vm.PropertyChanged += OnViewModelChanged;
        LibraryBody.Children.Add(new ProvisionalLibrary(vm));
    }

    private void OnViewModelChanged(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(MainViewModel.StatusAlert):
                FlashStatusBar();
                break;
            // The Bible grid has a library width of its own; the songs and the
            // Bible as a list share the other one.
            case nameof(MainViewModel.IsBibleTabActive) or nameof(MainViewModel.IsBibleGridView):
                SyncLibraryWidth();
                break;
        }
    }

    /// <summary>
    /// The places, folds and sizes saved from the last service, and the size
    /// of the window; they are saved again when it closes. «Volver al diseño
    /// original» also goes back to the learning layout, through
    /// <paramref name="uiMode"/>.
    /// </summary>
    public void AttachLayoutPersistence(MainWindowSettings settings, UiModeChoice uiMode)
    {
        _settings = settings;
        _uiMode = uiMode;

        _layout.RestoreSizes(settings);
        RestoreLayoutOptions();

        if (settings.ReadWindow() is { } bounds)
        {
            Width = Math.Max(MinWidth, bounds.Width);
            Height = Math.Max(MinHeight, bounds.Height);
            if (bounds.Maximized)
                WindowState = WindowState.Maximized;
        }

        Closing += (_, _) => SaveLayout();
    }

    private void SaveLayout()
    {
        if (_settings is null)
            return;

        try
        {
            CaptureSizes();
            _layout.SaveSizes(_settings);

            // Avalonia has no size to go back to from a maximized window: the
            // one saved before stays.
            var maximized = WindowState == WindowState.Maximized;
            var before = _settings.ReadWindow();
            _settings.WriteWindow(maximized
                ? new WindowBounds(before?.Width ?? Width, before?.Height ?? Height, Maximized: true)
                : new WindowBounds(Width, Height, Maximized: false));
        }
        catch
        {
            // El layout es cosmético: nunca debe impedir cerrar la app.
        }
    }

    // ── Errores que se ven ───────────────────────────────────────

    private static readonly Color StatusRed = Color.FromRgb(0xC4, 0x3B, 0x3B);
    private DispatcherTimer? _statusFlash;

    /// <summary>
    /// The status bar flashes red three times and the message turns white and
    /// bold for a few seconds, as in WPF: three pulses of 450 ms there and back,
    /// then a soft red for six seconds, then back to normal. It only draws:
    /// what is an alert is the view model's (StatusAlert).
    /// </summary>
    private void FlashStatusBar()
    {
        _statusFlash?.Stop();

        StatusLine.Foreground = Brushes.White;
        StatusLine.FontWeight = FontWeight.SemiBold;
        var soft = Color.FromArgb(0x30, StatusRed.R, StatusRed.G, StatusRed.B);

        // Six halves of a pulse (red, soft, red…), then the soft red stays.
        var step = 0;
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(450) };
        StatusBorder.Background = new SolidColorBrush(StatusRed);
        timer.Tick += (_, _) =>
        {
            step++;
            if (step < 6)
            {
                StatusBorder.Background = new SolidColorBrush(step % 2 == 1 ? soft : StatusRed);
                return;
            }

            if (step == 6)
            {
                StatusBorder.Background = new SolidColorBrush(soft);
                timer.Interval = TimeSpan.FromSeconds(6);
                return;
            }

            timer.Stop();
            StatusBorder.Background = Brushes.Transparent;
            StatusLine.ClearValue(TextBlock.FontWeightProperty);
            StatusLine.Foreground = this.FindResource("MutedBrush") as IBrush;
        };
        _statusFlash = timer;
        timer.Start();
    }
}
