using EcclesiaCast.Core.Media;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Presentation.Tests;

// These do not reach the internet: the search itself (the address, the
// answers of the service) belongs to MainViewModel; what is tested here is
// what the window decides around it.
[Collection("ViewModels")]
public sealed class PixabayViewModelTests
{
    private const string Welcome = "Buscá un fondo arriba.";

    private static PixabayHit Video(long id, string? author = "Ana", PixabayFile? file = null) =>
        new(id, "video", 1920, 1080, 12.4, "https://cdn.pixabay.com/t.jpg", author, null, null, file);

    private static PixabayHit Photo(long id) =>
        new(id, "foto", 4000, 3000, 0, "https://cdn.pixabay.com/p.jpg", " ", null, null, null);

    [Fact]
    public void Before_any_search_the_middle_shows_the_welcome_text()
    {
        using var world = new ViewModelWorld();
        var vm = new PixabayViewModel(world.Build(), Welcome, new UrlsOpened());

        Assert.Equal(Welcome, vm.CenterMessage);
        Assert.Equal("Bajar los elegidos", vm.AddText);
        Assert.False(vm.CanAdd);
        Assert.False(vm.HasMore);
    }

    [Fact]
    public async Task A_search_of_less_than_two_letters_only_says_so()
    {
        using var world = new ViewModelWorld();
        var vm = new PixabayViewModel(world.Build(), Welcome, new UrlsOpened());

        await vm.SearchAsync(" a ", photos: false, newSearch: true);

        Assert.Equal("Escribí qué fondo buscás.", vm.StatusText);
        Assert.Equal(Welcome, vm.CenterMessage);
        Assert.False(vm.IsBusy);
    }

    [Fact]
    public async Task Changing_the_kind_with_nothing_to_search_does_nothing()
    {
        using var world = new ViewModelWorld();
        var vm = new PixabayViewModel(world.Build(), Welcome, new UrlsOpened());

        await vm.KindChangedAsync(" x", photos: true);

        Assert.Equal(string.Empty, vm.StatusText);
    }

    [Fact]
    public void A_card_reads_like_it_always_did()
    {
        var video = new PixabayCardViewModel(Video(1), alreadyHave: true);
        var photo = new PixabayCardViewModel(Photo(2), alreadyHave: false);

        Assert.True(video.HasDuration);
        Assert.Equal("de Ana", video.AuthorLine);
        Assert.Equal("Video de 1920×1080, 0:12. Clic para elegirlo.", video.Tip);
        Assert.True(video.AlreadyHave);
        Assert.Equal("https://cdn.pixabay.com/t.jpg", video.ThumbnailUrl);

        Assert.False(photo.HasDuration);
        Assert.Equal("Pixabay", photo.AuthorLine);
        Assert.Equal("Foto de 4000×3000. Clic para elegirla.", photo.Tip);
    }

    [Fact]
    public void The_button_to_download_follows_the_cards_chosen()
    {
        using var world = new ViewModelWorld();
        var vm = new PixabayViewModel(world.Build(), Welcome, new UrlsOpened());
        var first = new PixabayCardViewModel(Video(1), false);
        var second = new PixabayCardViewModel(Photo(2), false);
        vm.Cards.Add(first);
        vm.Cards.Add(second);
        var changed = new List<string?>();
        vm.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        first.IsSelected = true;
        Assert.Equal("Bajar 1", vm.AddText);
        Assert.True(vm.CanAdd);

        second.IsSelected = true;
        Assert.Equal("Bajar 2", vm.AddText);
        Assert.Contains(nameof(PixabayViewModel.AddText), changed);

        first.IsSelected = false;
        second.IsSelected = false;
        Assert.Equal("Bajar los elegidos", vm.AddText);
        Assert.False(vm.CanAdd);
    }

    [Fact]
    public async Task Downloading_with_nothing_chosen_does_nothing()
    {
        using var world = new ViewModelWorld();
        var vm = new PixabayViewModel(world.Build(), Welcome, new UrlsOpened());

        await vm.AddSelectedAsync();

        Assert.Equal(string.Empty, vm.StatusText);
        Assert.False(vm.IsBusy);
    }

    [Fact]
    public async Task A_result_with_no_file_to_download_counts_as_failed_and_stays_chosen_no_more()
    {
        using var world = new ViewModelWorld();
        var vm = new PixabayViewModel(world.Build(), Welcome, new UrlsOpened());
        var card = new PixabayCardViewModel(Video(1, file: null), false) { IsSelected = true };
        vm.Cards.Add(card);

        await vm.AddSelectedAsync();

        Assert.Equal("No se pudo bajar. Revisá la conexión y el espacio en el disco.", vm.StatusText);
        Assert.False(card.IsSelected);
        Assert.False(vm.IsBusy);
    }

    [Fact]
    public async Task A_result_already_in_the_library_says_all_of_them_were_there()
    {
        using var world = new ViewModelWorld();
        var main = world.Build();
        var hit = Video(7, file: new PixabayFile("https://cdn.pixabay.com/v.mp4", 1920, 1080));
        // No search was made, so the name is built with an empty query.
        var path = main.PixabayFilePath(hit, string.Empty);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await File.WriteAllBytesAsync(path, [1]);
        main.ImportMediaFiles([path]);
        Assert.True(main.HasMediaFile(path));
        var vm = new PixabayViewModel(main, Welcome, new UrlsOpened());
        vm.Cards.Add(new PixabayCardViewModel(hit, true) { IsSelected = true });

        await vm.AddSelectedAsync();

        Assert.Equal("Ya los tenías todos.", vm.StatusText);
    }

    [Fact]
    public void The_file_of_a_result_is_kept_inside_the_library()
    {
        using var world = new ViewModelWorld();
        var main = world.Build();
        var hit = Video(7, file: new PixabayFile("https://cdn.pixabay.com/v.mp4", 1920, 1080));

        var path = main.PixabayFilePath(hit, "mar");

        Assert.Equal("fondos-pixabay", Path.GetFileName(Path.GetDirectoryName(path)));
        Assert.Equal(PixabayBackgrounds.FileName(hit, "mar"), Path.GetFileName(path));
    }

    private sealed class UrlsOpened : IShell
    {
        public List<string> Urls { get; } = [];

        public void OpenUrl(string url) => Urls.Add(url);

        public void OpenFolder(string folder) => throw new NotSupportedException();

        public void ShowInFolder(string file) => throw new NotSupportedException();
    }

    /// <summary>A search that answers what the test says, never the internet.</summary>
    private sealed class FakeLibrary(params PixabayHit[] hits) : IPixabayLibrary
    {
        public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged
        {
            add { }
            remove { }
        }

        public System.Collections.ObjectModel.ObservableCollection<string> MediaTabs { get; } = ["Fondos"];

        public string SelectedMediaTab { get; set; } = "Fondos";

        public Task<PixabayPage> SearchPixabayAsync(string query, bool photos, int page, CancellationToken cancel) =>
            Task.FromResult(new PixabayPage(hits, HasMore: false));

        public bool HasMediaFile(string path) => false;

        public string PixabayFilePath(PixabayHit hit, string query) => hit.Id.ToString();

        public Task<(int Added, int Failed)> AddPixabayAsync(
            IReadOnlyList<PixabayHit> chosen, string query, IProgress<string> progress, CancellationToken cancel) =>
            Task.FromResult((chosen.Count, 0));
    }

    /// <summary>Pictures as the bytes they were read from, so the test sees which width was asked.</summary>
    private sealed class BytesAsPictures : IImageFactory
    {
        public List<int?> Widths { get; } = [];

        public object? FromFile(string path, int? decodeWidth = null) => null;

        public object? FromBytes(byte[] bytes, int? decodeWidth = null)
        {
            Widths.Add(decodeWidth);
            return bytes;
        }

        public (int Width, int Height)? ReadSize(byte[] bytes) => null;
    }

    [Fact]
    public void The_credit_opens_the_site_of_pixabay()
    {
        var shell = new UrlsOpened();
        var vm = new PixabayViewModel(new FakeLibrary(), Welcome, shell);

        vm.OpenCredit();

        Assert.Equal("Fotos y videos de Pixabay", vm.Credit);
        Assert.Equal(["https://pixabay.com"], shell.Urls);
    }

    [Fact]
    public async Task Each_result_gets_its_small_picture_read_at_card_size()
    {
        var images = new BytesAsPictures();
        var read = new List<string>();
        var thumbnails = new PixabayThumbnails(images, (url, _) =>
        {
            read.Add(url);
            return Task.FromResult(new byte[] { (byte)read.Count });
        });
        var vm = new PixabayViewModel(new FakeLibrary(Video(1), Photo(2)), Welcome, new UrlsOpened(), thumbnails);

        await vm.SearchAsync("cruz", photos: false, newSearch: true);

        Assert.Equal(["https://cdn.pixabay.com/t.jpg", "https://cdn.pixabay.com/p.jpg"], read);
        Assert.Equal([320, 320], images.Widths);
        Assert.All(vm.Cards, card => Assert.NotNull(card.Thumbnail));
    }

    [Fact]
    public async Task Without_someone_to_read_them_the_cards_keep_only_the_address()
    {
        var vm = new PixabayViewModel(new FakeLibrary(Video(1)), Welcome, new UrlsOpened());

        await vm.SearchAsync("cruz", photos: false, newSearch: true);

        Assert.Null(Assert.Single(vm.Cards).Thumbnail);
    }

    [Fact]
    public async Task A_small_picture_that_cannot_be_read_leaves_the_card_dark()
    {
        var thumbnails = new PixabayThumbnails(new BytesAsPictures(),
            (_, _) => Task.FromException<byte[]>(new HttpRequestException("sin conexión")));
        var vm = new PixabayViewModel(new FakeLibrary(Video(1)), Welcome, new UrlsOpened(), thumbnails);

        await vm.SearchAsync("cruz", photos: false, newSearch: true);

        Assert.Null(Assert.Single(vm.Cards).Thumbnail);
    }

    [Fact]
    public async Task No_more_than_a_few_are_read_at_once_and_closing_stops_the_rest()
    {
        var waiting = new List<TaskCompletionSource<byte[]>>();
        var thumbnails = new PixabayThumbnails(new BytesAsPictures(), (_, cancel) =>
        {
            var reading = new TaskCompletionSource<byte[]>();
            cancel.Register(() => reading.TrySetCanceled(cancel));
            waiting.Add(reading);
            return reading.Task;
        });
        var hits = Enumerable.Range(1, 6).Select(i => Video(i)).ToArray();
        var vm = new PixabayViewModel(new FakeLibrary(hits), Welcome, new UrlsOpened(), thumbnails);

        await vm.SearchAsync("cruz", photos: false, newSearch: true);
        Assert.Equal(PixabayThumbnails.AtOnce, waiting.Count);

        vm.Cancel();
        await Task.Yield();

        Assert.Equal(PixabayThumbnails.AtOnce, waiting.Count);
        Assert.All(waiting, reading => Assert.True(reading.Task.IsCanceled));
        Assert.All(vm.Cards, card => Assert.Null(card.Thumbnail));
    }

    [Fact]
    public async Task A_new_search_stops_the_small_pictures_of_the_last_one_and_more_results_does_not()
    {
        var waiting = new List<(string Url, TaskCompletionSource<byte[]> Reading)>();
        var thumbnails = new PixabayThumbnails(new BytesAsPictures(), (url, cancel) =>
        {
            // A reader that never ends, as with the slow internet of a church.
            var reading = new TaskCompletionSource<byte[]>();
            cancel.Register(() => reading.TrySetCanceled(cancel));
            lock (waiting)
                waiting.Add((url, reading));
            return reading.Task;
        });
        var hits = Enumerable.Range(1, 6).Select(i => Video(i)).ToArray();
        var vm = new PixabayViewModel(new FakeLibrary(hits), Welcome, new UrlsOpened(), thumbnails);

        await vm.SearchAsync("cruz", photos: false, newSearch: true);
        var first = Readings(waiting);
        Assert.Equal(PixabayThumbnails.AtOnce, first.Count);

        // «Ver más resultados» adds cards: what was being read goes on.
        await vm.SearchAsync("cruz", photos: false, newSearch: false);
        await Task.Yield();
        Assert.All(first, reading => Assert.False(reading.Task.IsCompleted));
        Assert.Equal(PixabayThumbnails.AtOnce, Readings(waiting).Count);

        // Another search: the old ones stop and the new ones start.
        await vm.SearchAsync("luz", photos: false, newSearch: true);
        await Until(() => Readings(waiting).Count == 2 * PixabayThumbnails.AtOnce);

        Assert.All(first, reading => Assert.True(reading.Task.IsCanceled));
        var news = Readings(waiting).Skip(PixabayThumbnails.AtOnce).ToList();
        Assert.All(news, reading => Assert.False(reading.Task.IsCompleted));
        Assert.Equal(hits.Length, vm.Cards.Count);

        vm.Cancel();
    }

    private static List<TaskCompletionSource<byte[]>> Readings(List<(string Url, TaskCompletionSource<byte[]> Reading)> waiting)
    {
        lock (waiting)
            return waiting.Select(w => w.Reading).ToList();
    }

    private static async Task Until(Func<bool> done)
    {
        for (var i = 0; i < 200 && !done(); i++)
            await Task.Delay(10);
        Assert.True(done());
    }
}
