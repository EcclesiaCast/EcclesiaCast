using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Services;

namespace EcclesiaCast.Presentation.Tests;

/// <summary>
/// What a system without a PDF reader (the Mac, for now) or without
/// PowerPoint to drive says when a document is brought in (batch 23). On
/// Windows both pieces are there and nothing changes.
/// </summary>
[Collection(nameof(DocumentImporterTests))]
public sealed class DocumentImporterTests : IDisposable
{
    private readonly IDocumentRenderer? _documentsBefore = PlatformServices.Documents;
    private readonly IDeckConverter? _decksBefore = PlatformServices.Decks;

    public void Dispose()
    {
        PlatformServices.Documents = _documentsBefore;
        PlatformServices.Decks = _decksBefore;
    }

    [Theory]
    [InlineData("anuncios.pdf")]
    [InlineData("anuncios.pptx")]
    [InlineData("anuncios.PPT")]
    public async Task Without_a_PDF_reader_it_says_so_and_copies_nothing(string file)
    {
        PlatformServices.Documents = null;
        PlatformServices.Decks = null;

        Assert.Equal(DocumentImporter.NoDocumentsHere, DocumentImporter.CannotBringIn(file));

        // It answers before the data folder is touched (no Paths are needed to get here).
        var result = await DocumentImporter.ImportAsync(Path.Combine(Path.GetTempPath(), "no-existe", file));
        Assert.Empty(result.Pages);
        Assert.Equal(DocumentImporter.NoDocumentsHere, result.Error);

        var again = await DocumentImporter.ReimportAsync(Path.Combine(Path.GetTempPath(), "no-existe", "pagina-001.png"));
        Assert.Equal(DocumentImporter.NoDocumentsHere, again.Error);
    }

    [Fact]
    public void With_a_PDF_reader_and_no_PowerPoint_a_deck_is_asked_as_a_PDF()
    {
        PlatformServices.Documents = new Reader();
        PlatformServices.Decks = null;

        Assert.Null(DocumentImporter.CannotBringIn("anuncios.pdf"));
        Assert.Equal(DocumentImporter.DeckAsPdf, DocumentImporter.CannotBringIn("anuncios.pptx"));
        Assert.Contains("Exportar → PDF", DocumentImporter.DeckAsPdf, StringComparison.Ordinal);
    }

    [Fact]
    public void Where_both_are_there_as_on_Windows_nothing_is_said()
    {
        PlatformServices.Documents = new Reader();
        PlatformServices.Decks = new Converter();

        Assert.Null(DocumentImporter.CannotBringIn("anuncios.pdf"));
        Assert.Null(DocumentImporter.CannotBringIn("anuncios.pptx"));
        Assert.Null(DocumentImporter.CannotBringIn("anuncios.ppt"));
    }

    [Fact]
    public void The_texts_speak_of_the_Mac_and_never_of_Windows()
    {
        Assert.DoesNotContain("Windows", DocumentImporter.NoDocumentsHere, StringComparison.Ordinal);
        Assert.DoesNotContain("Windows", DocumentImporter.DeckAsPdf, StringComparison.Ordinal);
        Assert.Contains("Mac", DocumentImporter.NoDocumentsHere, StringComparison.Ordinal);
    }

    private sealed class Reader : IDocumentRenderer
    {
        public Task<IRenderableDocument> OpenAsync(string pdfPath) => throw new NotSupportedException();
    }

    private sealed class Converter : IDeckConverter
    {
        public bool IsInstalled => true;

        public string? ToPdf(string deckPath, CancellationToken cancel = default) => null;

        public IReadOnlyList<string?>? ToPptx(IReadOnlyList<string> deckPaths, CancellationToken cancel = default) => null;
    }
}
