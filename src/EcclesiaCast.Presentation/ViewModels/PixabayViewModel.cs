using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.Strings;

namespace EcclesiaCast.Presentation.ViewModels;

/// <summary>One result of the search, as a card that can be chosen.</summary>
public sealed partial class PixabayCardViewModel(PixabayHit hit, bool alreadyHave) : ObservableObject
{
    public PixabayHit Hit { get; } = hit;

    /// <summary>The small picture, read from Pixabay in the background.</summary>
    public string ThumbnailUrl => Hit.Thumbnail;

    /// <summary>
    /// The small picture already read (by <see cref="Services.PixabayThumbnails"/>), for the
    /// screens that cannot read one from an address by themselves; null until it arrives.
    /// </summary>
    [ObservableProperty]
    private object? _thumbnail;

    public bool AlreadyHave { get; } = alreadyHave;

    public bool HasDuration => Hit.DurationText.Length > 0;

    public string AuthorLine => string.IsNullOrWhiteSpace(Hit.Author) ? "Pixabay" : string.Format(Textos.Medios_Pixabay_De, Hit.Author);

    public string Tip => Hit.IsVideo
        ? string.Format(Textos.Medios_Pixabay_AyudaVideo, Hit.Width, Hit.Height, Hit.DurationText)
        : string.Format(Textos.Medios_Pixabay_AyudaFoto, Hit.Width, Hit.Height);

    [ObservableProperty]
    private bool _isSelected;

    /// <summary>The small video to play while the mouse is on it; null for a photo.</summary>
    public string? PreviewUrl { get; } = PixabayBackgrounds.PreviewUrl(hit);

    /// <summary>
    /// The picture of that video now playing (what the screen knows how to
    /// draw, kept as an object); null shows the thumbnail.
    /// </summary>
    [ObservableProperty]
    private object? _previewFrame;
}

/// <summary>
/// Backs «Buscar fondos en Pixabay»: searches, pages, remembers the chosen
/// ones and downloads them into the open media tab. The window only shows
/// <see cref="Cards"/>, <see cref="StatusText"/>, <see cref="CenterMessage"/>,
/// <see cref="HasMore"/> and the state of the buttons.
/// </summary>
public sealed partial class PixabayViewModel : ObservableObject
{
    private readonly IPixabayLibrary _main;
    private readonly string _welcomeText;
    private readonly IShell _shell;
    private readonly PixabayThumbnails? _thumbnails;
    private readonly CancellationTokenSource _closing = new();
    private CancellationTokenSource? _work;

    // The small pictures of the current search: a new search stops them, so
    // the old ones do not keep the turns while the new ones wait. Closing the
    // window stops them too (it is linked to _closing).
    private CancellationTokenSource _pictures;
    private string _query = string.Empty;
    private bool _photos;
    private int _page;

    // What is said in the middle when there are no results (none found, or
    // the search is not available yet): the welcome text when nothing was searched.
    private string? _centerMessage;

    /// <param name="thumbnails">
    /// Who brings the small pictures to the cards; null when the screen reads
    /// them from <see cref="PixabayCardViewModel.ThumbnailUrl"/> by itself (WPF).
    /// </param>
    public PixabayViewModel(IPixabayLibrary main, string welcomeText, IShell shell, PixabayThumbnails? thumbnails = null)
    {
        _main = main;
        _welcomeText = welcomeText;
        _shell = shell;
        _thumbnails = thumbnails;
        _pictures = CancellationTokenSource.CreateLinkedTokenSource(_closing.Token);
        Cards.CollectionChanged += (_, e) =>
        {
            foreach (PixabayCardViewModel card in e.NewItems ?? Array.Empty<object>())
            {
                // A card chosen or let go changes the button to download.
                card.PropertyChanged += (_, _) => RefreshDerived();
                if (_thumbnails is not null)
                    _ = _thumbnails.LoadAsync(card, _pictures.Token);
            }

            RefreshDerived();
        };
    }

    /// <summary>The credit at the bottom, which opens <see cref="PixabayBackgrounds.Site"/>.</summary>
    public string Credit => PixabayBackgrounds.Credit;

    /// <summary>The credit was clicked: Pixabay's site, in the browser.</summary>
    public void OpenCredit() => _shell.OpenUrl(PixabayBackgrounds.Site);

    public ObservableCollection<PixabayCardViewModel> Cards { get; } = [];

    /// <summary>The line at the bottom.</summary>
    [ObservableProperty]
    private string _statusText = string.Empty;

    /// <summary>True when there are more pages to ask for.</summary>
    [ObservableProperty]
    private bool _hasMore;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanAdd), nameof(CanLoadMore), nameof(CenterMessage), nameof(AddText))]
    private bool _isBusy;

    /// <summary>The text in the middle, or empty when it is not shown.</summary>
    public string CenterMessage
    {
        get
        {
            var message = Cards.Count > 0 || IsBusy ? null
                : _centerMessage ?? (string.IsNullOrEmpty(_query) ? _welcomeText : null);
            return message ?? string.Empty;
        }
    }

    public bool CanLoadMore => !IsBusy;

    public int SelectedCount => Cards.Count(c => c.IsSelected);

    public bool CanAdd => SelectedCount > 0 && !IsBusy;

    public string AddText => SelectedCount switch
    {
        0 => Textos.Medios_Pixabay_BajarElegidos,
        1 => Textos.Medios_Pixabay_BajarUno,
        _ => string.Format(Textos.Medios_Pixabay_BajarVarios, SelectedCount),
    };

    /// <summary>Raised when a new search empties the list, so the window goes back to the top.</summary>
    public event EventHandler? ResultsCleared;

    /// <summary>The kind (videos or photos) was changed: it searches again if there is something to search for.</summary>
    public Task KindChangedAsync(string queryText, bool photos) =>
        queryText.Trim().Length >= 2 ? SearchAsync(queryText, photos, newSearch: true) : Task.CompletedTask;

    /// <summary>A search with what the operator typed, or the next page of the last one.</summary>
    public async Task SearchAsync(string queryText, bool photos, bool newSearch)
    {
        if (IsBusy)
            return;

        if (newSearch)
        {
            var query = queryText.Trim();
            if (query.Length < 2)
            {
                StatusText = Textos.Medios_Pixabay_SinTexto;
                return;
            }

            _query = query;
            _photos = photos;
            _page = 0;

            // The pictures of the cards that go away stop; «Ver más
            // resultados» (not a new search) adds cards and stops nothing.
            // The old source is not disposed: a picture still finishing may
            // look at its token.
            _pictures.Cancel();
            _pictures = CancellationTokenSource.CreateLinkedTokenSource(_closing.Token);
            Cards.Clear();
            ResultsCleared?.Invoke(this, EventArgs.Empty);
        }

        _centerMessage = null;
        Busy(Textos.Medios_Pixabay_Buscando);
        _work = new CancellationTokenSource();
        try
        {
            var page = await _main.SearchPixabayAsync(_query, _photos, _page + 1, _work.Token);
            _page++;
            foreach (var hit in page.Hits)
            {
                Cards.Add(new PixabayCardViewModel(hit, _main.HasMediaFile(_main.PixabayFilePath(hit, _query))));
            }

            HasMore = page.HasMore;
            StatusText = string.Empty;
            if (Cards.Count == 0)
                _centerMessage = string.Format(_photos ? Textos.Medios_Pixabay_SinFotos : Textos.Medios_Pixabay_SinVideos, _query);
        }
        catch (PixabaySearchException ex)
        {
            if (Cards.Count == 0)
            {
                StatusText = string.Empty;
                _centerMessage = ex.Message;
            }
            else
            {
                StatusText = ex.Message;
            }
        }
        catch (OperationCanceledException)
        {
            // The window was closed.
        }
        finally
        {
            Idle();
        }
    }

    /// <summary>Downloads the chosen cards into the open media tab.</summary>
    public async Task AddSelectedAsync()
    {
        var chosen = Cards.Where(c => c.IsSelected).Select(c => c.Hit).ToList();
        if (chosen.Count == 0 || IsBusy)
            return;

        if (DiskSpaceWarning.Check() is { } lowSpace)
        {
            Notice.Show(lowSpace, DiskSpaceWarning.Title, NoticeKind.Warning);
            return;
        }

        Busy(Textos.Medios_Pixabay_BajandoSimple);
        _work = new CancellationTokenSource();
        try
        {
            var progress = new Progress<string>(text => StatusText = text);
            var (added, failed) = await _main.AddPixabayAsync(chosen, _query, progress, _work.Token);
            foreach (var card in Cards)
                card.IsSelected = false;

            StatusText = (added, failed) switch
            {
                (0, 0) => Textos.Medios_Pixabay_YaTenias,
                (_, 0) => string.Format(Textos.Medios_Pixabay_Listo, added, FactoryNames.Tab(_main.SelectedMediaTab)),
                (0, _) => Textos.Pixabay_NoSePudoBajar,
                _ => string.Format(Textos.Medios_Pixabay_ConFallos, added, failed),
            };
        }
        catch (OperationCanceledException)
        {
            // The window was closed in the middle: what was downloaded stays.
        }
        finally
        {
            Idle();
        }
    }

    /// <summary>The window was closed: a search or download in the middle stops, and so do the small pictures.</summary>
    public void Cancel()
    {
        _work?.Cancel();
        _closing.Cancel();
    }

    private void Busy(string status)
    {
        StatusText = status;
        IsBusy = true;
    }

    private void Idle() => IsBusy = false;

    private void RefreshDerived()
    {
        OnPropertyChanged(nameof(SelectedCount));
        OnPropertyChanged(nameof(CanAdd));
        OnPropertyChanged(nameof(AddText));
        OnPropertyChanged(nameof(CenterMessage));
    }
}
