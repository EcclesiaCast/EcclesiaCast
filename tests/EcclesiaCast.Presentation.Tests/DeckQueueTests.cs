using System.Text;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.Strings;

namespace EcclesiaCast.Presentation.Tests;

/// <summary>What the queue says when PowerPoint does not end, does not open a deck, or would ask for a password.</summary>
[Collection(nameof(DocumentImporterTests))]
public sealed class DeckQueueTests : IDisposable
{
    private static readonly byte[] OldOffice = [0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1];

    private readonly IDeckConverter? _decksBefore = PlatformServices.Decks;
    private readonly string _folder = Directory.CreateTempSubdirectory("ecclesiacast-decks-").FullName;

    public void Dispose()
    {
        PlatformServices.Decks = _decksBefore;
        Directory.Delete(_folder, recursive: true);
    }

    [Fact]
    public async Task One_that_never_ends_does_not_keep_the_next_waiting_for_ever()
    {
        var stuck = new Decks { Hold = true };
        var queue = new QueuedDecks(stuck, longestDeck: TimeSpan.FromMilliseconds(1));
        var first = Task.Run(() => queue.ToPdf("a.pptx"));
        await stuck.Started.Task.WaitAsync(TimeSpan.FromSeconds(30));

        var second = Task.Run(() => queue.ToPdf("b.pptx"));

        var said = await Assert.ThrowsAsync<DeckException>(() => second.WaitAsync(TimeSpan.FromSeconds(30)));
        Assert.Equal(Textos.Medios_PowerPoint_Ocupado, said.Message);

        // Once PowerPoint answers, the queue goes on as before.
        stuck.Let.Set();
        await first;
        Assert.NotNull(queue.ToPdf("b.pptx"));
    }

    [Fact]
    public void Songs_behind_a_stuck_PowerPoint_say_so_and_the_others_are_read()
    {
        PlatformServices.Decks = new Decks { Busy = true };
        var damaged = Write("nueva.pptx", "x"u8.ToArray());

        var songs = PowerPointSongReader.Read(["vieja.ppt", damaged]);

        Assert.Equal(Textos.Medios_PowerPoint_Ocupado, songs[0].Problem);
        Assert.Equal(Textos.Canciones_PowerPoint_Danada, songs[1].Problem);
    }

    [Fact]
    public void A_deck_PowerPoint_cannot_open_is_not_taken_for_a_missing_PowerPoint()
    {
        var said = Assert.Throws<DeckException>(() => new QueuedDecks(new Decks { Fails = true }).ToPdf("a.pptx"));

        Assert.Equal(Textos.Medios_PowerPoint_NoSePudo, said.Message);
    }

    [Fact]
    public void Without_PowerPoint_it_still_answers_null()
    {
        var queue = new QueuedDecks(new Decks { IsInstalled = false });

        Assert.Null(queue.ToPdf("a.pptx"));
        Assert.Null(queue.ToPptx(["a.ppt"]));
    }

    [Fact]
    public void A_deck_with_a_password_never_reaches_PowerPoint()
    {
        var decks = new Decks();
        var queue = new QueuedDecks(decks);
        var locked = Write("clave.ppt", [.. OldOffice, .. UserAtom(encrypted: true)]);
        var open = Write("abierta.ppt", [.. OldOffice, .. UserAtom(encrypted: false)]);

        var said = Assert.Throws<DeckException>(() => queue.ToPdf(locked));
        Assert.Equal(Textos.Medios_PowerPoint_ConClave, said.Message);

        // Among several, only the locked one is left without its copy.
        Assert.Equal([null, open + "x"], queue.ToPptx([locked, open])!);
        Assert.Equal([null], queue.ToPptx([locked])!);
        Assert.Equal([open], decks.Asked);
    }

    [Fact]
    public void The_password_is_seen_in_both_formats_wherever_it_falls()
    {
        var name = Encoding.Unicode.GetBytes("EncryptedPackage");

        Assert.True(DeckPassword.IsAsked(Write("a.pptx", [.. OldOffice, .. new byte[900], .. name])));
        // Across the two blocks it is read in.
        Assert.True(DeckPassword.IsAsked(Write("b.pptx", [.. OldOffice, .. new byte[(1 << 16) - 20], .. name])));
        Assert.True(DeckPassword.IsAsked(Write("c.ppt", [.. OldOffice, .. new byte[(1 << 16) - 14], .. UserAtom(true)])));
        Assert.False(DeckPassword.IsAsked(Write("d.ppt", [.. OldOffice, .. new byte[900], .. UserAtom(false)])));
        // An ordinary .pptx is a zip: it may hold those letters and asks for nothing.
        Assert.False(DeckPassword.IsAsked(Write("e.pptx", [.. "PK\u0003\u0004"u8, .. new byte[90], .. name])));
        Assert.False(DeckPassword.IsAsked(Path.Combine(_folder, "no-existe.ppt")));
    }

    /// <summary>The record of a .ppt that says whether it is encrypted.</summary>
    private static byte[] UserAtom(bool encrypted) =>
    [
        0, 0, 0xF6, 0x0F, 0x20, 0, 0, 0, 0x14, 0, 0, 0,
        .. encrypted ? new byte[] { 0xDF, 0xC4, 0xD1, 0xF3 } : [0x5F, 0xC0, 0x91, 0xE3],
        .. new byte[40],
    ];

    private string Write(string name, byte[] content)
    {
        var path = Path.Combine(_folder, name);
        File.WriteAllBytes(path, content);
        return path;
    }

    private sealed class Decks : IDeckConverter
    {
        public bool IsInstalled { get; init; } = true;

        public bool Hold { get; init; }

        public bool Fails { get; init; }

        public bool Busy { get; init; }

        public List<string> Asked { get; } = [];

        public TaskCompletionSource Started { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public ManualResetEventSlim Let { get; } = new();

        public string? ToPdf(string deckPath, CancellationToken cancel = default)
        {
            Started.TrySetResult();
            if (Hold)
                Let.Wait(TimeSpan.FromSeconds(60), CancellationToken.None);
            return Fails ? null : deckPath + ".pdf";
        }

        public IReadOnlyList<string?>? ToPptx(IReadOnlyList<string> deckPaths, CancellationToken cancel = default)
        {
            if (Busy)
                throw new DeckException(Textos.Medios_PowerPoint_Ocupado);
            Asked.AddRange(deckPaths);
            return [.. deckPaths.Select(p => p + "x")];
        }
    }
}
