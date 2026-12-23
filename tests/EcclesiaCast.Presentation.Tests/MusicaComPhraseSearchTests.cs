using EcclesiaCast.Presentation.Services;

namespace EcclesiaCast.Presentation.Tests;

/// <summary>The search of lyrics by a line, with what the page would answer; nothing goes to musica.com.</summary>
public sealed class MusicaComPhraseSearchTests
{
    private const string First = """["https://www.musica.com/letras.asp?letra=11","LETRA UNO - Ana | Musica.com"]""";
    private const string Second = """["https://www.musica.com/letras.asp?letra=22","LETRA DOS - Eva | Musica.com"]""";

    private static string Page(string query, bool empty, params string[] links) =>
        $$"""{"query":"{{query}}","links":[{{string.Join(",", links)}}],"empty":{{(empty ? "true" : "false")}}}""";

    [Fact]
    public async Task It_waits_for_the_new_page_and_for_the_whole_list()
    {
        var asked = new List<string>();
        var answers = new Queue<string>(
        [
            "null", // Still loading.
            Page("la de antes", false, Second), // The search before is still there.
            Page("una frase", false),
            Page("una frase", false, First),
            Page("una frase", false, First, Second, First), // They were not all there yet.
            Page("una frase", false, First, Second, First),
        ]);

        var hits = await MusicaComPhraseSearch.SearchAsync(
            "una frase", asked.Add, _ => Task.FromResult(answers.Dequeue()), CancellationToken.None);

        Assert.Equal(["11", "22"], hits.Select(h => h.Url[^2..]));
        Assert.Empty(answers);
        Assert.EndsWith("letras.asp?q=una%20frase&ref=si", Assert.Single(asked));
    }

    [Fact]
    public async Task Nothing_found_is_an_empty_list_at_once()
    {
        var hits = await MusicaComPhraseSearch.SearchAsync(
            "zzz", _ => { }, _ => Task.FromResult(Page("zzz", true)), CancellationToken.None);

        Assert.Empty(hits);
    }

    [Fact]
    public async Task Another_search_stops_this_one()
    {
        using var other = new CancellationTokenSource();
        var search = MusicaComPhraseSearch.SearchAsync("zzz", _ => { }, _ => Task.FromResult("null"), other.Token);
        other.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => search);
    }
}
