using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.Strings;

namespace EcclesiaCast.Presentation.Tests;

/// <summary>PowerPoint one at a time and cancellable, with a pretend PowerPoint.</summary>
[Collection(nameof(DocumentImporterTests))]
public sealed class DeckImportTests : IDisposable
{
    private readonly IDocumentRenderer? _documentsBefore = PlatformServices.Documents;
    private readonly IDeckConverter? _decksBefore = PlatformServices.Decks;

    public void Dispose()
    {
        PlatformServices.Documents = _documentsBefore;
        PlatformServices.Decks = _decksBefore;
    }

    [Fact]
    public async Task Two_conversions_never_run_at_once()
    {
        var slow = new SlowDecks();
        var queue = new QueuedDecks(slow);

        var first = Task.Run(() => queue.ToPdf("a.pptx"));
        var second = Task.Run(() => queue.ToPptx(["b.ppt"]));
        await slow.Started.Task.WaitAsync(TimeSpan.FromSeconds(10));
        await Task.Delay(100);

        Assert.Equal(1, slow.Calls);
        slow.Let.Set();
        await Task.WhenAll(first, second).WaitAsync(TimeSpan.FromSeconds(10));
        Assert.Equal(2, slow.Calls);
        Assert.Equal(1, slow.MostAtOnce);
    }

    [Fact]
    public async Task A_conversion_cancelled_while_it_waits_its_turn_never_starts()
    {
        var slow = new SlowDecks();
        var queue = new QueuedDecks(slow);
        var first = Task.Run(() => queue.ToPdf("a.pptx"));
        await slow.Started.Task.WaitAsync(TimeSpan.FromSeconds(10));
        using var cancel = new CancellationTokenSource();
        var second = Task.Run(() => queue.ToPdf("b.pptx", cancel.Token));

        cancel.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => second.WaitAsync(TimeSpan.FromSeconds(10)));
        slow.Let.Set();
        await first;
        Assert.Equal(1, slow.Calls);
    }

    [Fact]
    public async Task Closing_waits_for_the_one_in_hand_and_starts_no_other()
    {
        var slow = new SlowDecks();
        var queue = new QueuedDecks(slow);
        var first = Task.Run(() => queue.ToPdf("a.pptx"));
        await slow.Started.Task.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.False(queue.Close(TimeSpan.FromMilliseconds(50)));
        slow.Let.Set();
        Assert.True(queue.Close(TimeSpan.FromSeconds(10)));
        await first;

        Assert.ThrowsAny<OperationCanceledException>(() => queue.ToPdf("b.pptx"));
        Assert.Equal(1, slow.Calls);
    }

    [Fact]
    public async Task Cancelling_brings_nothing_in_and_deletes_what_PowerPoint_makes_later()
    {
        using var world = new ViewModelWorld();
        var main = world.Build(textPrompt: new ScriptedPrompt(0));
        var slow = new SlowDecks();
        PlatformServices.Documents = new OnePage();
        PlatformServices.Decks = new QueuedDecks(slow);
        var deck = Path.Combine(PlatformServices.Paths.DataFolder, "anuncios.pptx");
        Directory.CreateDirectory(PlatformServices.Paths.DataFolder);
        File.WriteAllText(deck, "x");
        var tabs = main.MediaTabs.Count;

        main.ImportMediaFiles([deck]);
        await slow.Started.Task.WaitAsync(TimeSpan.FromSeconds(10));
        Assert.True(main.IsConvertingDeck);
        main.CancelDeckCommand.Execute(null);
        // The notice comes last: after the mark is off and the media are read again.
        await Until(() => main.StatusText == Textos.Medios_PowerPoint_Cancelado);

        Assert.False(main.IsConvertingDeck);
        Assert.Equal(tabs, main.MediaTabs.Count);
        slow.Let.Set();
        await Until(() => slow.Made is { } made && !File.Exists(made));
    }

    [Fact]
    public async Task A_deck_becomes_a_presentation_of_its_pages()
    {
        using var world = new ViewModelWorld();
        var main = world.Build(textPrompt: new ScriptedPrompt(0));
        var slow = new SlowDecks();
        slow.Let.Set();
        PlatformServices.Documents = new OnePage();
        PlatformServices.Decks = new QueuedDecks(slow);
        var deck = Path.Combine(PlatformServices.Paths.DataFolder, "anuncios.pptx");
        Directory.CreateDirectory(PlatformServices.Paths.DataFolder);
        File.WriteAllText(deck, "x");

        main.ImportMediaFiles([deck]);
        // «Anuncios» is already a tab of its own, so the new one is numbered.
        await Until(() => main.MediaTabs.Contains("anuncios (2)") && !main.IsConvertingDeck);

        Assert.False(File.Exists(slow.Made));
    }

    private static async Task Until(Func<bool> done)
    {
        for (var i = 0; i < 1000 && !done(); i++)
            await Task.Delay(10);
        Assert.True(done());
    }

    /// <summary>A PowerPoint that takes until <see cref="Let"/>, and writes a temporary file.</summary>
    private sealed class SlowDecks : IDeckConverter
    {
        private int _running;

        public bool IsInstalled => true;

        public TaskCompletionSource Started { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public ManualResetEventSlim Let { get; } = new();

        public int Calls { get; private set; }

        public int MostAtOnce { get; private set; }

        public string? Made { get; private set; }

        public string? ToPdf(string deckPath, CancellationToken cancel = default)
        {
            Work();
            var made = Path.Combine(Path.GetTempPath(), $"ecclesiacast-test-{Guid.NewGuid():N}.pdf");
            File.WriteAllText(made, "%PDF");
            return Made = made;
        }

        public IReadOnlyList<string?>? ToPptx(IReadOnlyList<string> deckPaths, CancellationToken cancel = default)
        {
            Work();
            return new string?[deckPaths.Count];
        }

        private void Work()
        {
            Calls++;
            MostAtOnce = Math.Max(MostAtOnce, Interlocked.Increment(ref _running));
            Started.TrySetResult();
            Let.Wait(TimeSpan.FromSeconds(30));
            Interlocked.Decrement(ref _running);
        }
    }

    private sealed class OnePage : IDocumentRenderer, IRenderableDocument
    {
        public int PageCount => 1;

        public Task<IRenderableDocument> OpenAsync(string pdfPath) => Task.FromResult<IRenderableDocument>(this);

        public Task RenderPageAsync(int index, string target, int longEdge)
        {
            File.WriteAllText(target, "png");
            return Task.CompletedTask;
        }
    }
}
