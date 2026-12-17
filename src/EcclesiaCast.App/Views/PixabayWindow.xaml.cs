using System.ComponentModel;
using System.Windows;
using EcclesiaCast.App.Services;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.App.Views;

/// <summary>
/// «Buscar fondos en Pixabay»: searches, shows what it found, and downloads
/// the chosen ones into a tab of the media bar. It stays open beside the
/// program (it is not modal) while it downloads.
/// </summary>
public partial class PixabayWindow : Window
{
    private readonly PixabayViewModel _viewModel;
    private readonly WebVideoPreview _preview;

    public PixabayWindow(IPixabayLibrary library, IShell shell)
    {
        InitializeComponent();
        // The tab list and the chosen tab are the main program's.
        DataContext = library;
        _viewModel = new PixabayViewModel(library, EmptyText.Text, shell);
        Results.ItemsSource = _viewModel.Cards;
        CreditText.Text = _viewModel.Credit;
        _viewModel.PropertyChanged += ViewModel_PropertyChanged;
        _preview = new WebVideoPreview(Dispatcher);
        _viewModel.ResultsCleared += (_, _) =>
        {
            _preview.Stop();
            Scroller.ScrollToTop();
        };
        ShowState();
        Loaded += (_, _) => QueryBox.Focus();
        Closed += (_, _) =>
        {
            _viewModel.Cancel();
            _preview.Stop();
        };
    }

    private bool Photos => PhotosRadio.IsChecked == true;

    private void ViewModel_PropertyChanged(object? sender, PropertyChangedEventArgs e) => ShowState();

    private void ShowState()
    {
        StatusLine.Text = _viewModel.StatusText;
        var message = _viewModel.CenterMessage;
        EmptyText.Text = message;
        EmptyText.Visibility = message.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
        MoreButton.Visibility = _viewModel.HasMore ? Visibility.Visible : Visibility.Collapsed;
        MoreButton.IsEnabled = _viewModel.CanLoadMore;
        AddButton.IsEnabled = _viewModel.CanAdd;
        AddButton.Content = _viewModel.AddText;
    }

    private void Search_Click(object sender, RoutedEventArgs e) =>
        _ = _viewModel.SearchAsync(QueryBox.Text, Photos, newSearch: true);

    private void Kind_Click(object sender, RoutedEventArgs e) =>
        _ = _viewModel.KindChangedAsync(QueryBox.Text, Photos);

    private void More_Click(object sender, RoutedEventArgs e) =>
        _ = _viewModel.SearchAsync(QueryBox.Text, Photos, newSearch: false);

    private async void Add_Click(object sender, RoutedEventArgs e) => await _viewModel.AddSelectedAsync();

    // ── Vista previa al pasar el mouse por un video ─────────────────

    private void Card_MouseEnter(object sender, System.Windows.Input.MouseEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: PixabayCardViewModel { PreviewUrl: { } url } card })
            _preview.Start(url, frame => card.PreviewFrame = frame);
    }

    private void Card_MouseLeave(object sender, System.Windows.Input.MouseEventArgs e) => _preview.Stop();

    private void Credit_Click(object sender, RoutedEventArgs e) => _viewModel.OpenCredit();

    private void Close_Click(object sender, RoutedEventArgs e) => Close();
}
