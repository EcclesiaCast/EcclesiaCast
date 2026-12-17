using System.ComponentModel;
using System.Windows;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.App.Views;

/// <summary>
/// Brings songs over from another program (ProPresenter, EasyWorship or
/// Holyrics) or from PowerPoint presentations, one song each. What is looked
/// for, what is listed and how it is imported is in <see cref="SongImportViewModel"/>;
/// this window places the controls and asks for files and folders.
/// </summary>
public partial class SongImportWindow : Window
{
    private readonly SongImportViewModel _viewModel;

    public SongImportWindow(SongImportViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        _viewModel.PropertyChanged += ViewModel_PropertyChanged;

        Loaded += (_, _) => DiscoverAll();
    }

    /// <summary>
    /// The X (or Alt+F4) cannot close it half way through an import: the songs
    /// would go on being saved out of sight and its end would find no window.
    /// </summary>
    protected override void OnClosing(CancelEventArgs e)
    {
        if (!_viewModel.CanClose)
            e.Cancel = true;

        base.OnClosing(e);
    }

    private void ViewModel_PropertyChanged(object? sender, PropertyChangedEventArgs e) => ShowState();

    /// <summary>The texts and buttons follow the view model.</summary>
    private void ShowState()
    {
        HeaderText.Text = _viewModel.HeaderText;
        RootText.Text = _viewModel.RootText;
        ImportButton.IsEnabled = _viewModel.ImportEnabled;
        BrowseButton.ToolTip = _viewModel.BrowseTip.Length > 0 ? _viewModel.BrowseTip : null;
        CloudWarning.Visibility = _viewModel.CloudWarningVisible ? Visibility.Visible : Visibility.Collapsed;
        CloudWarningText.Text = _viewModel.CloudWarningText;

        // While files are being read or songs imported, nothing can be changed.
        var free = !_viewModel.IsImporting;
        CancelButton.IsEnabled = free;
        BrowseButton.IsEnabled = free;
        ProPresenterChoice.IsEnabled = free;
        EasyWorshipChoice.IsEnabled = free;
        HolyricsChoice.IsEnabled = free;
        PowerPointChoice.IsEnabled = free;
        HolyricsFiles.IsEnabled = free;
        PowerPointFiles.IsEnabled = free;
        LibrariesList.IsEnabled = free;
        Progress.Visibility = free ? Visibility.Collapsed : Visibility.Visible;
        ProgressText.Visibility = Progress.Visibility;
        if (!free)
        {
            ProgressText.Text = _viewModel.ProgressText;
            Progress.IsIndeterminate = _viewModel.ProgressIndeterminate;
            Progress.Maximum = _viewModel.ProgressMaximum;
            Progress.Value = _viewModel.ProgressValue;
        }
    }

    /// <summary>Opens on the Holyrics choice (the Importar canciones tutorial shows its «Abrir archivos…»).</summary>
    public void ChooseHolyrics() => HolyricsChoice.IsChecked = true;

    /// <summary>Opens on the PowerPoint choice (the menu entry for presentations, and the tutorial).</summary>
    public void ChoosePowerPoint() => PowerPointChoice.IsChecked = true;

    /// <summary>How many songs were actually added (0 if cancelled).</summary>
    public int Imported => _viewModel.Imported;

    /// <summary>Line for the operator's status bar.</summary>
    public string Summary => _viewModel.Summary;

    // ── Descubrimiento ───────────────────────────────────────────

    private void DiscoverAll()
    {
        var first = _viewModel.DiscoverAll();
        ShowLabels();
        Choice(first).IsChecked = true;
    }

    private System.Windows.Controls.RadioButton Choice(SongImportSource source) => source switch
    {
        SongImportSource.ProPresenter => ProPresenterChoice,
        SongImportSource.EasyWorship => EasyWorshipChoice,
        SongImportSource.Holyrics => HolyricsChoice,
        _ => PowerPointChoice,
    };

    private void ShowLabels()
    {
        ProPresenterChoice.Content = _viewModel.ChoiceLabel(SongImportSource.ProPresenter);
        EasyWorshipChoice.Content = _viewModel.ChoiceLabel(SongImportSource.EasyWorship);
        HolyricsChoice.Content = _viewModel.ChoiceLabel(SongImportSource.Holyrics);
        PowerPointChoice.Content = _viewModel.ChoiceLabel(SongImportSource.PowerPoint);
    }

    private void Source_Checked(object sender, RoutedEventArgs e)
    {
        if (!_viewModel.Discovered)
            return;

        _viewModel.SelectSource(ReferenceEquals(sender, EasyWorshipChoice) ? SongImportSource.EasyWorship
            : ReferenceEquals(sender, HolyricsChoice) ? SongImportSource.Holyrics
            : ReferenceEquals(sender, PowerPointChoice) ? SongImportSource.PowerPoint
            : SongImportSource.ProPresenter);
        ShowList();
    }

    /// <summary>Puts the libraries found for the chosen program in the list.</summary>
    private void ShowList()
    {
        LibrariesList.ItemsSource = null;
        LibrariesList.ItemsSource = _viewModel.Rows;

        ListTitle.Text = _viewModel.ListTitle;
        HolyricsPanel.Visibility = _viewModel.IsHolyrics ? Visibility.Visible : Visibility.Collapsed;
        PowerPointPanel.Visibility = _viewModel.IsPowerPoint ? Visibility.Visible : Visibility.Collapsed;
        BrowseButton.Visibility = _viewModel.IsFromFiles ? Visibility.Collapsed : Visibility.Visible;
        ShowState();
    }

    /// <summary>
    /// The way in for the free Holyrics: files saved from its «Guardar» or
    /// «Exportación en lote» (.json or .txt).
    /// </summary>
    private void HolyricsFiles_Click(object sender, RoutedEventArgs e)
    {
        if (_viewModel.IsImporting)
            return;

        if (new Platform.WpfDialogs().OpenFiles(_viewModel.HolyricsFilesRequest()) is not { } files)
            return;

        _viewModel.ReadHolyricsFiles(files);
        ShowLabels();
        ShowList();
    }

    /// <summary>PowerPoint: the operator picks the presentations, one song each.</summary>
    private async void PowerPointFiles_Click(object sender, RoutedEventArgs e)
    {
        if (_viewModel.IsImporting)
            return;

        if (new Platform.WpfDialogs().OpenFiles(SongImportViewModel.PowerPointFilesRequest()) is not { } files)
            return;

        await _viewModel.ReadPowerPointFilesAsync(files);
        ShowLabels();
        ShowList();
    }

    /// <summary>The 👁 of a song read from a presentation: how it came out.</summary>
    private void Preview_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: SongLibraryRow { Preview: { } song } row })
            new SongPreviewWindow(song, row.Detail) { Owner = this }.ShowDialog();
    }

    private void Browse_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.OpenFolderDialog { Title = _viewModel.BrowseTitle };
        if (dialog.ShowDialog() != true)
            return;

        if (!_viewModel.Browse(dialog.FolderName))
            return;

        ShowLabels();
        ShowList();
    }

    /// <summary>Opens the first library that has undownloaded songs.</summary>
    private void OpenFolder_Click(object sender, RoutedEventArgs e)
    {
        if (_viewModel.FolderToOpen() is not { } folder)
            return;

        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
        {
            FileName = folder,
            UseShellExecute = true,
        });
    }

    private void CheckAll_Click(object sender, RoutedEventArgs e) => _viewModel.SetAll(true);

    private void CheckNone_Click(object sender, RoutedEventArgs e) => _viewModel.SetAll(false);

    // ── Importación ──────────────────────────────────────────────

    private async void Import_Click(object sender, RoutedEventArgs e)
    {
        if (await _viewModel.ImportAsync(
                async () => await System.Windows.Threading.Dispatcher.Yield(System.Windows.Threading.DispatcherPriority.Background)))
            DialogResult = true;
    }
}
