using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Core.Songs.Web;
using EcclesiaCast.Desktop.Services;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Services;
using Microsoft.Extensions.DependencyInjection;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>The search of lyrics by a line, with a browser of pretend: nothing goes to musica.com.</summary>
public sealed class BrowserPhraseSearchTests
{
    private readonly FakeWebBrowsers _browsers = new();

    private FakeWebWindow Browser => _browsers.LastWindow;

    private void AnswerEverything() => _browsers.Prepare = b => b.Answer = _ =>
        $$"""{"query":"{{(b.Address!.Contains("q=uno") ? "uno" : "dos")}}","links":[["https://www.musica.com/letras.asp?letra=5","LETRA CORO - Ana | Musica.com"]],"empty":false}""";

    [AvaloniaFact]
    public async Task It_uses_one_hidden_browser_until_it_is_closed()
    {
        AnswerEverything();
        var search = new BrowserPhraseSearch(_browsers);

        Assert.Single(await search.SearchAsync("uno", CancellationToken.None));
        Assert.Single(await search.SearchAsync("dos", CancellationToken.None));
        Assert.Single(_browsers.Windows);
        Assert.Equal(WebWindowKind.Reader, Browser.Kind);

        // One that fell is replaced at the next search.
        Browser.Fail(WebFailure.BrowserGone);
        Assert.True(Browser.IsDisposed);
        Assert.Single(await search.SearchAsync("uno", CancellationToken.None));
        Assert.Equal(2, _browsers.Windows.Count);

        search.Dispose();
        Assert.True(Browser.IsDisposed);
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)] // As on a Mac.
    public async Task The_window_promises_it_only_with_a_browser_and_closes_it(bool withBrowser)
    {
        AnswerEverything();
        using var program = new ProgramTests.TestProgram(withBrowser ? new SystemParts { Web = _browsers } : null);
        var window = AvaloniaWebSongSearchDialog.Create(
            program.Services.GetRequiredService<SongSaver>(),
            program.Services.GetRequiredService<ISongRepository>(),
            new RecordingShell(), program.Services.GetService<IWebBrowserFactory>());
        window.Show();
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(withBrowser, window.ViewModel.PhraseSearchPromised);
        Assert.Equal(withBrowser, window.ViewModel.BrowserSearch is not null);
        // Opening the window starts no browser: only a search does.
        Assert.Empty(_browsers.Windows);
        if (withBrowser)
            Assert.Single(await window.ViewModel.BrowserSearch!("uno", CancellationToken.None));

        window.Close();
        Dispatcher.UIThread.RunJobs();
        Assert.All(_browsers.Windows, b => Assert.True(b.IsDisposed));
        Assert.Equal(withBrowser ? 1 : 0, _browsers.Windows.Count);
    }
}
