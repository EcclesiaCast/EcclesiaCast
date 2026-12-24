using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using EcclesiaCast.Desktop.Platform;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>What only Windows gives the program (batch 28t), with pretend parts.</summary>
[Collection("Programa")]
public sealed class WindowsPartsTests
{
    [AvaloniaFact]
    public void Without_the_parts_of_Windows_nothing_of_them_is_there()
    {
        using var program = new ProgramTests.TestProgram();

        Assert.Null(PlatformServices.Decks);
        var here = new AvaloniaPlatformInfo();
        Assert.False(here.IsAvailable(Feature.PowerPoint));
    }

    [AvaloniaFact]
    public void PowerPoint_brought_by_the_system_is_used_one_at_a_time()
    {
        var parts = new SystemParts { Decks = new NoDecks(), Documents = new NoDocuments() };
        using var program = new ProgramTests.TestProgram(parts);

        Assert.IsType<QueuedDecks>(PlatformServices.Decks);
        Assert.Same(parts.Documents, PlatformServices.Documents);
        Assert.True(new AvaloniaPlatformInfo(parts).IsAvailable(Feature.PowerPoint));
    }

    private sealed class NoDecks : IDeckConverter
    {
        public string? ToPdf(string deckPath, CancellationToken cancel = default) => null;

        public IReadOnlyList<string?>? ToPptx(IReadOnlyList<string> deckPaths, CancellationToken cancel = default) => null;
    }

    private sealed class NoDocuments : IDocumentRenderer
    {
        public Task<IRenderableDocument> OpenAsync(string pdfPath) => throw new NotSupportedException();
    }
}
