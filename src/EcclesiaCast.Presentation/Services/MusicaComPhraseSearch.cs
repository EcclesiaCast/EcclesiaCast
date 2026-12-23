using System.Text.Json;
using EcclesiaCast.Core.Songs.Web;

namespace EcclesiaCast.Presentation.Services;

/// <summary>
/// The full search of musica.com, the one that finds a song by a line of its
/// lyrics. The site hands it to Google's custom search, which only runs
/// inside a real browser, so an invisible one is driven to the search page and
/// the links are read once they appear. The browser is of whoever asks.
/// </summary>
public static class MusicaComPhraseSearch
{
    /// <summary>
    /// Lists the result links once Google has drawn them, and the query of
    /// the page it read: until the new page loads, the previous search is
    /// still there.
    /// </summary>
    private const string ReadResults = """
        (() => {
            const query = new URLSearchParams(location.search).get('q');
            const links = [...document.querySelectorAll('a.gs-title')]
                .map(a => [a.href, a.textContent.trim()])
                .filter(l => /letras\.asp\?letra=\d+/.test(l[0]));
            const empty = !!document.querySelector('.gs-no-results-result, .gs-snippet-noResult');
            return { query, links, empty };
        })()
        """;

    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(12);
    private static readonly TimeSpan PollEvery = TimeSpan.FromMilliseconds(300);

    /// <param name="navigate">Sends the browser to an address.</param>
    /// <param name="runScript">Runs a script in its page and gives what it answers, as JSON.</param>
    public static async Task<IReadOnlyList<WebSongHit>> SearchAsync(
        string query, Action<string> navigate, Func<string, Task<string>> runScript, CancellationToken cancel)
    {
        navigate(MusicaComParser.FullSearchUrl(query));

        var started = DateTime.UtcNow;
        var lastCount = -1;

        while (DateTime.UtcNow - started < Timeout)
        {
            await Task.Delay(PollEvery, cancel);

            var json = await runScript(ReadResults);
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Object
                || doc.RootElement.GetProperty("query").GetString() != query)
            {
                continue;
            }

            var links = doc.RootElement.GetProperty("links");
            if (doc.RootElement.GetProperty("empty").GetBoolean() && links.GetArrayLength() == 0)
                return [];

            // Google draws the results in one go, but wait for one more look
            // with the same count before trusting the list is complete.
            var count = links.GetArrayLength();
            if (count > 0 && count == lastCount)
                return Parse(links);
            lastCount = count;
        }

        return [];
    }

    private static List<WebSongHit> Parse(JsonElement links)
    {
        var hits = new List<WebSongHit>();
        foreach (var link in links.EnumerateArray())
        {
            var hit = MusicaComParser.ParseFullSearchResult(
                link[0].GetString() ?? "", link[1].GetString() ?? "");
            if (hit is not null && hits.All(h => h.Url != hit.Url))
                hits.Add(hit);
        }
        return hits;
    }
}
