using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using EcclesiaCast.Desktop.Services;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Views;

/// <summary>
/// «Buscar fondos en Pixabay», as <c>PixabayWindow</c> of WPF: searches, shows
/// what it found, and downloads the chosen ones into a tab of the media bar.
/// It stays open beside the program (it is not modal) while it downloads. What
/// it decides is in <see cref="PixabayViewModel"/>; the small pictures arrive
/// already read (<see cref="PixabayThumbnails"/>).
/// </summary>
public sealed partial class PixabayWindow : Window
{
    private readonly WebVideoPreview _preview = new();

    public PixabayWindow(IPixabayLibrary library, IShell shell, PixabayThumbnails thumbnails)
    {
        InitializeComponent();
        // The tab list and the chosen tab are the main program's.
        DataContext = library;
        ViewModel = new PixabayViewModel(library, EmptyText.Text ?? string.Empty, shell, thumbnails);
        Results.ItemsSource = ViewModel.Cards;
        CreditLink.Content = ViewModel.Credit;
        ViewModel.PropertyChanged += (_, _) => ShowState();
        ViewModel.ResultsCleared += (_, _) =>
        {
            _preview.Stop();
            Scroller.ScrollToHome();
        };
        ShowState();
        Opened += (_, _) => QueryBox.Focus();
        Closed += (_, _) =>
        {
            ViewModel.Cancel();
            _preview.Stop();
        };

        // From a card, Videos/Fotos or «Agregar a», Enter searches, as WPF's «Buscar» (IsDefault).
        WpfEnter.ReachesTheDefaultButton(this, Search);
    }

    /// <summary>What the window shows; the screens bench puts its sample cards here.</summary>
    public PixabayViewModel ViewModel { get; }

    private bool Photos => PhotosRadio.IsChecked == true;

    // ── Vista previa al pasar el mouse por un video ─────────────────

    private void Card_PointerEntered(object? sender, PointerEventArgs e)
    {
        if (sender is Control { DataContext: PixabayCardViewModel { PreviewUrl: { } url } card })
            _preview.Start(url, frame => card.PreviewFrame = frame);
    }

    private void Card_PointerExited(object? sender, PointerEventArgs e) => _preview.Stop();

    private void ShowState()
    {
        StatusLine.Text = ViewModel.StatusText;
        var message = ViewModel.CenterMessage;
        EmptyText.Text = message;
        EmptyText.IsVisible = message.Length > 0;
        MoreButton.IsVisible = ViewModel.HasMore;
        MoreButton.IsEnabled = ViewModel.CanLoadMore;
        AddButton.IsEnabled = ViewModel.CanAdd;
        AddButton.Content = ViewModel.AddText;
    }

    private void Search() => _ = ViewModel.SearchAsync(QueryBox.Text ?? string.Empty, Photos, newSearch: true);

    private void Search_Click(object? sender, RoutedEventArgs e) => Search();

    private void Kind_Click(object? sender, RoutedEventArgs e) =>
        _ = ViewModel.KindChangedAsync(QueryBox.Text ?? string.Empty, Photos);

    private void More_Click(object? sender, RoutedEventArgs e) =>
        _ = ViewModel.SearchAsync(QueryBox.Text ?? string.Empty, Photos, newSearch: false);

    private async void Add_Click(object? sender, RoutedEventArgs e) => await ViewModel.AddSelectedAsync();

    private void Credit_Click(object? sender, RoutedEventArgs e) => ViewModel.OpenCredit();

    private void Close_Click(object? sender, RoutedEventArgs e) => Close();
}
