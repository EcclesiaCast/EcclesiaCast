using System.Net;
using EcclesiaCast.Core.Displays;
using EcclesiaCast.Core.Feedback;
using EcclesiaCast.Core.Tests.Updates;

namespace EcclesiaCast.Core.Tests.Feedback;

public class FeedbackTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), $"ecclesiacast-feedback-test-{Guid.NewGuid():N}");

    public void Dispose()
    {
        try { Directory.Delete(_folder, recursive: true); } catch (IOException) { }
    }

    private sealed class FakeHandler(HttpStatusCode status = HttpStatusCode.OK, Exception? fail = null) : HttpMessageHandler
    {
        public string? Body { get; private set; }

        public Uri? Url { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (fail is not null)
                throw fail;
            Url = request.RequestUri;
            Body = await request.Content!.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(status);
        }
    }

    [Fact]
    public async Task Send_posts_every_field_to_the_form_with_its_id()
    {
        var handler = new FakeHandler();
        var sender = new FeedbackSender(new HttpClient(handler));

        var ok = await sender.SendAsync(new FeedbackMessage("Tengo una idea", "Que ande más rápido", "Pan de Vida", "a@b.com", "Versión: 1.1.0"));

        Assert.True(ok);
        Assert.Equal(FeedbackForm.SubmitUrl, handler.Url!.ToString());
        var body = Uri.UnescapeDataString(handler.Body!.Replace('+', ' '));
        Assert.Contains($"{FeedbackForm.KindField}=Tengo una idea", body);
        Assert.Contains($"{FeedbackForm.CommentField}=Que ande más rápido", body);
        Assert.Contains($"{FeedbackForm.ChurchField}=Pan de Vida", body);
        Assert.Contains($"{FeedbackForm.EmailField}=a@b.com", body);
        Assert.Contains($"{FeedbackForm.UsageField}=Versión: 1.1.0", body);
    }

    [Fact]
    public void A_message_without_a_comment_is_empty_even_with_the_usage_summary()
    {
        Assert.True(new FeedbackMessage("Algo no funcionó", "", "", "", "Versión: 1.4.0").IsEmpty);
        Assert.True(new FeedbackMessage("Algo no funcionó", "  \r\n ", "Pan de Vida", "a@b.com", "Versión: 1.4.0").IsEmpty);
        Assert.False(new FeedbackMessage("Algo no funcionó", "Se trabó el video", "", "", "").IsEmpty);
    }

    [Fact]
    public async Task Send_replaces_an_unknown_kind_with_the_last_option()
    {
        var handler = new FakeHandler();
        await new FeedbackSender(new HttpClient(handler)).SendAsync(new FeedbackMessage("inventado", "x", "", "", ""));

        Assert.Contains($"{FeedbackForm.KindField}={Uri.EscapeDataString("Otra cosa").Replace("%20", "+")}", handler.Body);
    }

    [Fact]
    public async Task Send_cuts_a_summary_that_is_too_long_instead_of_failing()
    {
        var handler = new FakeHandler();
        await new FeedbackSender(new HttpClient(handler)).SendAsync(new FeedbackMessage("Otra cosa", "x", "", "", new string('a', 50_000)));

        Assert.True(handler.Body!.Length < 25_000);
    }

    [Fact]
    public async Task Send_says_no_when_the_server_refuses_or_there_is_no_connection()
    {
        Assert.False(await new FeedbackSender(new HttpClient(new FakeHandler(HttpStatusCode.BadRequest)))
            .SendAsync(new FeedbackMessage("Otra cosa", "x", "", "", "")));
        Assert.False(await new FeedbackSender(new HttpClient(new FakeHandler(fail: new HttpRequestException())))
            .SendAsync(new FeedbackMessage("Otra cosa", "x", "", "", "")));
        Assert.False(await new FeedbackSender(new HttpClient(new FakeHandler(fail: new TaskCanceledException())))
            .SendAsync(new FeedbackMessage("Otra cosa", "x", "", "", "")));
    }

    [Fact]
    public void Usage_counts_opens_and_minutes_and_keeps_the_same_id()
    {
        var settings = new MemorySettings();
        var stats = new UsageStats(settings, () => new DateTime(2026, 11, 2));

        stats.RecordStart();
        var id = settings.Values["usage.id"];
        stats.RecordStart();
        stats.AddMinutes(50);
        stats.AddMinutes(0);
        stats.AddMinutes(-3);

        Assert.Equal(2, stats.Opens);
        Assert.Equal(50, stats.Minutes);
        Assert.Equal(id, settings.Values["usage.id"]);
        Assert.Equal("2026-11-02", settings.Values["usage.first"]);
    }

    private static readonly ComputerInfo Computer = new(
        "Intel Core i5-8250U  ",
        8,
        8L * 1024 * 1024 * 1024,
        ["Intel UHD Graphics 620 (controlador 31.0.101.2111)"],
        [
            new DisplayInfo(@"\.\DISPLAY1", 0, 0, 1920, 1080, true),
            new DisplayInfo(@"\.\DISPLAY2", 1920, 0, 1280, 720, false),
        ]);

    [Fact]
    public void Summary_has_the_numbers_and_nothing_of_the_library()
    {
        var settings = new MemorySettings();
        var stats = new UsageStats(settings, () => new DateTime(2026, 11, 2));
        stats.RecordStart();
        stats.AddMinutes(30);

        var error = new ErrorEntry(new DateTime(2026, 11, 2, 10, 5, 0), false, "1.1.0", "algo falló", ["Tipo: System.Exception"]);
        var text = stats.BuildSummary("1.1.0", "Windows 11", Computer, 12, false, [error]);

        Assert.Contains("Versión: 1.1.0", text);
        Assert.Contains("Veces que se abrió: 1", text);
        Assert.Contains("Minutos de uso (sin contar esta sesión): 30", text);
        Assert.Contains("Minutos de esta sesión: 12", text);
        Assert.Contains("La vez anterior se cerró mal: no", text);
        Assert.Contains("Errores recientes (1):", text);
        Assert.Contains("2026-11-02 10:05 [ERR] algo falló · versión 1.1.0", text);
        Assert.Contains("Tipo: System.Exception", text);
    }

    [Fact]
    public void Summary_describes_the_computer_without_device_names()
    {
        var text = new UsageStats(new MemorySettings()).BuildSummary("1.1.0", "Windows 11", Computer, 0, true, []);

        Assert.Contains("Procesador: Intel Core i5-8250U (8 hilos)", text);
        Assert.Contains("Memoria: 8 GB", text);
        Assert.Contains("Placa de video: Intel UHD Graphics 620 (controlador 31.0.101.2111)", text);
        Assert.Contains("Pantallas (2): 1920×1080 (principal), 1280×720", text);
        Assert.DoesNotContain("DISPLAY", text);
        Assert.Contains("La vez anterior se cerró mal: SÍ", text);
        Assert.Contains("Errores recientes: ninguno", text);
    }

    [Fact]
    public void Summary_says_so_when_the_computer_could_not_be_read()
    {
        var lines = new ComputerInfo("", 4, 0, [], []).Lines().ToList();

        Assert.Equal(
            [
                "Procesador: no se pudo saber (4 hilos)",
                "Memoria: no se pudo saber",
                "Placa de video: no se pudo saber",
                "Pantallas: no se pudo saber",
            ],
            lines);
    }


    [Fact]
    public void The_notice_waits_for_a_real_session_and_asks_once_per_version()
    {
        var settings = new MemorySettings();
        var now = new DateTime(2026, 11, 2);

        Assert.False(FeedbackPolicy.ShouldAskOnClose(settings, "1.1.0", now, sessionMinutes: 2));
        Assert.True(FeedbackPolicy.ShouldAskOnClose(settings, "1.1.0", now, sessionMinutes: 40));

        FeedbackPolicy.MarkAsked(settings, "1.1.0");
        Assert.False(FeedbackPolicy.ShouldAskOnClose(settings, "1.1.0", now, 40));
        Assert.True(FeedbackPolicy.ShouldAskOnClose(settings, "1.2.0", now, 40));
    }

    [Fact]
    public void Never_again_silences_every_version()
    {
        var settings = new MemorySettings();
        FeedbackPolicy.NeverAgain(settings);

        Assert.False(FeedbackPolicy.ShouldAskOnClose(settings, "9.9.9", new DateTime(2026, 11, 2), 60));
    }

    [Fact]
    public void The_notice_expires_by_itself()
    {
        Assert.False(FeedbackPolicy.ShouldAskOnClose(
            new MemorySettings(), "1.1.0", FeedbackForm.AutoPromptUntil.AddDays(1), 60));
    }

    [Fact]
    public void Crash_marker_reports_a_run_that_never_ended()
    {
        var first = new CrashMarker(_folder);
        Assert.False(first.Begin());

        // The program was killed: nobody called End.
        Assert.True(new CrashMarker(_folder).Begin());

        var clean = new CrashMarker(_folder);
        clean.End();
        Assert.False(new CrashMarker(_folder).Begin());
    }

    private static ErrorEntry Entry(string message, bool fatal = false) =>
        new(new DateTime(2026, 11, 2, 9, 0, 0), fatal, "1.5.0", message, ["Tipo: System.Exception"]);

    private string JournalFile => Path.Combine(_folder, "logs", "errores.jsonl");

    private ErrorJournal Journal() => new(JournalFile);

    [Fact]
    public void Journal_gives_the_newest_errors_first_and_keeps_them_between_runs()
    {
        Journal().Add(Entry("viejo"));
        Journal().Add(Entry("nuevo"));

        Assert.Equal(["nuevo", "viejo"], Journal().Latest().Select(e => e.Message));
    }

    [Fact]
    public void Journal_counts_a_repeated_error_instead_of_filling_up_with_it()
    {
        var journal = Journal();
        journal.Add(Entry("otro"));
        for (var i = 0; i < 30; i++)
            journal.Add(Entry("repetido"));

        var latest = journal.Latest();

        Assert.Equal(["repetido", "otro"], latest.Select(e => e.Message));
        Assert.Equal(30, latest[0].Times);
        Assert.Contains("repetido (×30)", ErrorJournal.Format(latest[0]).First());
    }

    [Fact]
    public void Journal_does_not_let_newer_errors_hide_the_fatal_one()
    {
        var journal = Journal();
        journal.Add(Entry("el que cerró", fatal: true));
        for (var i = 0; i < 8; i++)
            journal.Add(Entry($"error {i}"));

        var latest = journal.Latest(5);

        Assert.Equal(5, latest.Count);
        Assert.Equal("error 7", latest[0].Message);
        Assert.Contains("[FTL] el que cerró", ErrorJournal.Format(latest[^1]).First());
    }

    [Fact]
    public void Journal_skips_a_broken_line_and_a_missing_file_is_empty()
    {
        Assert.Empty(Journal().Latest());

        Journal().Add(Entry("entero"));
        File.AppendAllText(JournalFile, "{\"At\":\"2026-11");

        Assert.Equal("entero", Assert.Single(Journal().Latest()).Message);
    }

    [Fact]
    public void Origin_says_the_type_and_the_place_but_never_the_message()
    {
        Exception caught;
        try
        {
            try { throw new FileNotFoundException(@"No está C:\Users\Ana\Videos\Sublime gracia.mp4"); }
            catch (Exception inner) { throw new InvalidOperationException("Falló Sublime gracia", inner); }
        }
        catch (Exception ex) { caught = ex; }

        var lines = ErrorOrigin.Describe(caught);
        var text = string.Join("\n", lines);

        Assert.Equal("Tipo: System.InvalidOperationException", lines[0]);
        Assert.Contains("Causa: System.IO.FileNotFoundException", lines);
        Assert.Contains(nameof(Origin_says_the_type_and_the_place_but_never_the_message), text);
        Assert.DoesNotContain("Sublime", text);
        Assert.DoesNotContain(@"Users\", text);
    }

    [Fact]
    public void Origin_keeps_the_line_that_threw_and_our_own_without_their_folders()
    {
        var where = ErrorOrigin.Where(string.Join("\r\n",
            "   at System.Collections.Generic.Dictionary`2.TryInsert(TKey key, TValue value)",
            "   at System.Linq.Enumerable.ToDictionary(IEnumerable`1 source)",
            @"   at EcclesiaCast.App.ViewModels.MainViewModel.LoadBiblePassage(BibleReference reference) in C:\Users\Ana\repo\MainViewModel.Bible.cs:line 441",
            "--- End of stack trace from previous location ---",
            "   at EcclesiaCast.App.ViewModels.MainViewModel.SelectChapter(ChapterOption option)",
            "   at System.Windows.Controls.Button.OnClick()"));

        Assert.Equal(
            "System.Collections.Generic.Dictionary`2.TryInsert < "
            + "App.ViewModels.MainViewModel.LoadBiblePassage (MainViewModel.Bible.cs:441) < "
            + "App.ViewModels.MainViewModel.SelectChapter",
            where);
    }

    [Fact]
    public void Origin_of_an_error_without_exception_is_empty()
    {
        Assert.Empty(ErrorOrigin.Describe(null));
        Assert.Equal("", ErrorOrigin.Where(null));
    }
}
