using System.Diagnostics;
using System.Xml.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Avalonia.VisualTree;
using EcclesiaCast.Core.Spelling;
using EcclesiaCast.Core.Themes;
using EcclesiaCast.Desktop.Controls;
using EcclesiaCast.Desktop.Platform;
using EcclesiaCast.Desktop.Styles;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.ScreenSamples;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>
/// The spelling checker of the text boxes (batch 28q), with the real Spanish
/// dictionary and the church's words in a temporary folder.
/// </summary>
[Collection("Programa")]
public sealed class SpellCheckingTests : IDisposable
{
    /// <summary>One for all the tests: opening the dictionary takes some tenths of a second.</summary>
    private static readonly Lazy<HunspellWords> Spanish = new(HunspellWords.Open);

    private readonly string _folder = Path.Combine(Path.GetTempPath(), "ec-ortografia-" + Guid.NewGuid().ToString("N"));
    private readonly List<Window> _windows = [];

    public SpellCheckingTests() =>
        PlatformServices.Spelling = new SpellChecker(HunspellWords.Open, new ChurchDictionary(_folder));

    public void Dispose()
    {
        foreach (var window in _windows)
            window.Close();
        PlatformServices.Spelling = null;
        if (Directory.Exists(_folder))
            Directory.Delete(_folder, recursive: true);
    }

    // ── El diccionario ───────────────────────────────────────────

    [Theory]
    // Voseo, tuteo and the «vosotros» of the Bible, all at once.
    [InlineData("tenés podés querés sos vení cantá levantate adoralo rendite decime")]
    [InlineData("tienes puedes quieres eres ven canta levántate adóralo ríndete dime sáname límpiame")]
    [InlineData("sois habéis tenéis vuestro vuestra venid cantad alabadle seréis estáis")]
    [InlineData("canción corazón espíritu pingüino ñandú computadora celular ustedes manejar chévere")]
    [InlineData("Jehová Yahvé Jesucristo Getsemaní Goliat Capernaúm Nicodemo maranata aleluya amén hosanna")]
    [InlineData("Precoro estribillo intro evangelístico cristocéntrico discipulado")]
    public void These_words_are_right(string words) =>
        Assert.Equal("", string.Join(" ", words.Split(' ').Where(w => !Spanish.Value.Knows(w))));

    [Theory]
    [InlineData("cancion", "canción")]
    [InlineData("Corazon", "Corazón")]
    [InlineData("alabansa", "alabanza")]
    [InlineData("grasia", "gracia")]
    [InlineData("Señro", "Señor")]
    [InlineData("haver", "haber")]
    [InlineData("exelente", "excelente")]
    [InlineData("Jehova", "Jehová")]
    public void These_are_wrong_and_the_right_one_is_offered(string wrong, string right)
    {
        Assert.False(Spanish.Value.Knows(wrong));
        Assert.Contains(right, PlatformServices.Spelling!.Suggest(wrong));
    }

    [Fact]
    public void Every_word_of_our_own_list_is_one_the_dictionary_lacks()
    {
        var words = HunspellWords.ChurchWords().ToList();
        Assert.True(words.Count > 400);
        Assert.All(words, w => Assert.Matches(@"^[\p{L}]+$", w));
        Assert.All(words, w => Assert.True(Spanish.Value.Knows(w), w));
    }

    // ── Las mismas cajas que en WPF ──────────────────────────────

    /// <summary>The boxes WPF checks in each file, and where they are on this side.</summary>
    [Fact]
    public void The_same_boxes_as_in_WPF_are_checked()
    {
        // The three of the operator's window are tabs of their own here.
        var here = Count("EcclesiaCast.Desktop", "*.axaml");
        var main = here.Where(f => f.Key is "QuickTextTab" or "OverlayTab" or "NotesTab").Sum(f => f.Value);
        foreach (var tab in new[] { "QuickTextTab", "OverlayTab", "NotesTab" })
            here.Remove(tab);
        here["MainWindow"] = main;

        var wpf = Count("EcclesiaCast.App", "*.xaml");
        Assert.Equal(12, wpf.Values.Sum());
        Assert.Equal(wpf.OrderBy(f => f.Key), here.OrderBy(f => f.Key));

        static Dictionary<string, int> Count(string project, string files) =>
            Directory.GetFiles(Path.Combine(TextFileTests.Root, "src", project), files, SearchOption.AllDirectories)
                .Where(f => !f.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar)
                    && !f.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar))
                .Select(f => (Name: Path.GetFileNameWithoutExtension(f),
                    Boxes: XDocument.Load(f).Descendants().Count(e => e.Name.LocalName == "TextBox" && e.Attributes()
                        .Any(a => a.Name.LocalName is "SpellChecking.Enabled" or "SpellCheck.IsEnabled" && a.Value == "True"))))
                .Where(f => f.Boxes > 0)
                .ToDictionary(f => f.Name, f => f.Boxes);
    }

    // ── El subrayado ─────────────────────────────────────────────

    [AvaloniaFact]
    public async Task Doubtful_words_are_marked_and_the_labels_are_not()
    {
        var box = Open("[Precoroo]\nCantaré una cancion\nal Señro x2");
        await Checked(box);
        Assert.Equal("cancion|Señro", Marked(box));
        Assert.True(RedPixels(box) > 20);

        box.Text = "Cantaré una canción";
        await Checked(box);
        Assert.Equal("", Marked(box));
        Assert.Equal(0, RedPixels(box));
    }

    [AvaloniaFact]
    public async Task The_word_being_written_waits_until_the_caret_leaves_it()
    {
        var box = Open("");
        box.Focus();
        Type(box, "una cancion");
        await Checked(box);
        Assert.Equal("", Marked(box));

        Type(box, " ");
        await Checked(box);
        Assert.Equal("cancion", Marked(box));

        // Writing further on does not touch it.
        Type(box, "nueva");
        await Checked(box);
        Assert.Equal("cancion", Marked(box));
    }

    [AvaloniaFact]
    public async Task Leaving_the_word_with_the_arrows_or_the_box_marks_it()
    {
        var box = Open("sí ");
        box.Focus();
        box.CaretIndex = 3;
        Type(box, "cancion");
        await Checked(box);
        Assert.Equal("", Marked(box));
        box.CaretIndex = 5;
        Assert.Equal("", Marked(box));
        box.CaretIndex = 0;
        Assert.Equal("cancion", Marked(box));

        box.CaretIndex = box.Text!.Length;
        Type(box, "n");
        await Checked(box);
        Assert.Equal("", Marked(box));
        ((StackPanel)box.Parent!).Children.OfType<Button>().Single().Focus();
        Assert.Equal("cancionn", Marked(box));
    }

    /// <summary>The line is under its word, on both lines when the box is narrow.</summary>
    [AvaloniaFact]
    public async Task The_line_is_drawn_under_the_word()
    {
        var box = Open("canción nueva alabansa", width: 110);
        await Checked(box);
        var letters = box.GetVisualDescendants().OfType<TextPresenter>().Single();
        Assert.True(letters.TextLayout.TextLines.Count > 1);
        var word = letters.TextLayout.HitTestTextRange(14, 8).Single();
        var red = RedArea(box);
        var at = letters.TranslatePoint(word.Position, SpellChecking.UnderlineOf(box)!)!.Value;
        Assert.InRange(red.X, at.X - 2, at.X + 3);
        Assert.InRange(red.Right, at.X + word.Width - 4, at.X + word.Width + 3);
        Assert.InRange(red.Y, at.Y + word.Height / 2, at.Y + word.Height);
        Assert.InRange(red.Bottom, at.Y + word.Height / 2, at.Y + word.Height + 2);
    }

    /// <summary>Of a long text only what is in sight is drawn, also after scrolling.</summary>
    [AvaloniaFact]
    public async Task Scrolling_draws_the_lines_that_come_into_sight()
    {
        var box = Open(string.Join("\n", Enumerable.Repeat("una cancion", 200)));
        await Checked(box);
        Assert.Equal(200, SpellChecking.UnderlineOf(box)!.Shown.Count());
        var height = SpellChecking.UnderlineOf(box)!.Bounds.Height;
        Assert.True(height > 2000);
        Assert.True(RedArea(box).Bottom < 300);

        box.CaretIndex = box.Text!.Length;
        box.Focus();
        ScreenBenchTests.Settle();
        ScreenBenchTests.Settle();
        Assert.True(RedArea(box).Y > height - 300);
        Assert.True(RedArea(box).Bottom > height - 30);
    }

    /// <summary>
    /// A letter that is being put together (´ and then «a») is in the box
    /// before it is in the text: the lines after it move along.
    /// </summary>
    [AvaloniaFact]
    public async Task The_line_stays_under_its_word_while_an_accent_waits_for_its_letter()
    {
        var box = Open("una cancion");
        await Checked(box);
        box.CaretIndex = 0;
        ScreenBenchTests.Settle();
        var before = RedArea(box);
        var letters = box.GetVisualDescendants().OfType<TextPresenter>().Single();
        letters.PreeditText = "mmm";
        ScreenBenchTests.Settle();
        var word = letters.TextLayout.HitTestTextRange(7, 7).Single();
        Assert.InRange(RedArea(box).X, word.X - 2, word.X + 3);
        Assert.True(RedArea(box).X > before.X + 20);
    }

    // ── Sin frenar al escribir ───────────────────────────────────

    /// <summary>Nobody calls for it: a moment after writing, on another thread, and only the line that changed.</summary>
    [AvaloniaFact]
    public async Task Only_the_line_that_changed_is_looked_at_and_never_on_the_screens_thread()
    {
        var checker = new Recorder(PlatformServices.Spelling!);
        PlatformServices.Spelling = checker;
        var box = Open("Cantaré una cancion\nal Señor\ny al cordero");
        await Until(() => Marked(box) == "cancion");
        Assert.Equal(["Cantaré una cancion\nal Señor\ny al cordero"], checker.Checked);

        checker.Checked.Clear();
        box.Focus();
        box.CaretIndex = 28;
        Type(box, " grasia ");
        await Until(() => Marked(box) == "cancion|grasia");
        Assert.All(checker.Checked, line => Assert.StartsWith("al Señor", line));
        Assert.All(checker.Checked, line => Assert.DoesNotContain("cordero", line));
        Assert.False(checker.OnTheScreensThread);

        // Looking for the suggestions neither: they take longer.
        (await RightClick(box, 14)).Hide();
        Assert.Equal(["cancion"], checker.Suggested);
        Assert.False(checker.OnTheScreensThread);
    }

    private sealed class Recorder(ISpellChecker real) : ISpellChecker
    {
        public List<string> Checked { get; } = [];
        public List<string> Suggested { get; } = [];
        public bool OnTheScreensThread { get; private set; }

        public event EventHandler? WordsChanged { add => real.WordsChanged += value; remove => real.WordsChanged -= value; }

        public IReadOnlyList<TextRange> Check(string text, TextRange range)
        {
            OnTheScreensThread |= Dispatcher.UIThread.CheckAccess();
            Checked.Add(text.Substring(range.Start, range.Length));
            return real.Check(text, range);
        }

        public IReadOnlyList<string> Suggest(string word)
        {
            OnTheScreensThread |= Dispatcher.UIThread.CheckAccess();
            Suggested.Add(word);
            return real.Suggest(word);
        }

        public void Add(string word) => real.Add(word);
    }

    // ── El menú ──────────────────────────────────────────────────

    [AvaloniaFact]
    public async Task Right_click_offers_the_words_and_one_undo_brings_the_old_one_back()
    {
        var box = Open("Cantaré una cancion nueva");
        await Checked(box);
        box.Focus();
        var menu = await RightClick(box, 14);
        Assert.Equal(["canción", "-", "Agregar «cancion» al diccionario", "Ignorar en este texto", "-", "Cortar", "Copiar", "Pegar"], Rows(menu));

        Choose(menu, "canción");
        Assert.Equal("Cantaré una canción nueva", box.Text);
        Assert.True(box.IsFocused);
        await Checked(box);
        Assert.Equal("", Marked(box));

        box.Undo();
        Assert.Equal("Cantaré una cancion nueva", box.Text);
        await Checked(box);
        Assert.Equal("cancion", Marked(box));
        box.Redo();
        Assert.Equal("Cantaré una canción nueva", box.Text);
    }

    [AvaloniaFact]
    public async Task Undoing_a_correction_leaves_what_was_written_before()
    {
        var box = Open("");
        box.Focus();
        Type(box, "una cancion ");
        await Checked(box);
        Choose(await RightClick(box, 6), "canción");
        Assert.Equal("una canción ", box.Text);
        box.Undo();
        Assert.Equal("una cancion ", box.Text);
    }

    [AvaloniaFact]
    public async Task An_added_word_is_not_marked_in_any_box_and_goes_to_the_file()
    {
        var one = Open("la Ñacurutú");
        var other = Open("otra Ñacurutú");
        await Checked(one);
        await Checked(other);
        Assert.Equal("Ñacurutú", Marked(one));

        Choose(await RightClick(one, 5), "Agregar «Ñacurutú» al diccionario");
        await Until(() => Marked(one) == "" && Marked(other) == "");
        Assert.EndsWith("Ñacurutú" + Environment.NewLine, File.ReadAllText(Path.Combine(_folder, "diccionario.lex")));
    }

    [AvaloniaFact]
    public async Task An_ignored_word_is_marked_in_the_other_boxes()
    {
        var one = Open("cancion y cancion");
        var other = Open("cancion");
        await Checked(one);
        await Checked(other);
        Choose(await RightClick(one, 2), "Ignorar en este texto");
        Assert.Equal("", Marked(one));
        one.Text += " otra cancion";
        await Checked(one);
        Assert.Equal("", Marked(one));
        Assert.Equal("cancion", Marked(other));
        Assert.DoesNotContain("cancion", File.ReadAllLines(Path.Combine(_folder, "diccionario.lex")));
    }

    /// <summary>On a word that is right, the box's own menu, in Spanish; and it comes back after ours.</summary>
    [AvaloniaFact]
    public async Task The_copy_and_paste_menu_is_still_there()
    {
        EcclesiaCastTheme.NameTextMenu(Application.Current!);
        var box = Open("Cantaré una cancion");
        await Checked(box);
        box.Focus();
        var plain = box.ContextFlyout;
        Assert.NotNull(plain);

        await RightClick(box, 14, close: true);
        Assert.Same(plain, box.ContextFlyout);

        box.SelectionStart = 0;
        box.SelectionEnd = 7;
        var menu = await RightClick(box, 2);
        Assert.Same(plain, menu);
        Assert.Equal(["Cortar", "Copiar", "Pegar"], Rows(menu));
        Assert.Equal("Cantaré", box.SelectedText);
        menu.Hide();
    }

    [AvaloniaFact]
    public async Task Our_menu_cuts_what_was_selected()
    {
        var box = Open("Cantaré una cancion");
        await Checked(box);
        box.Focus();
        box.SelectionStart = 8;
        box.SelectionEnd = 19;
        var menu = await RightClick(box, 14);
        Assert.Equal("una cancion", box.SelectedText);
        Choose(menu, "Cortar");
        await Until(() => box.Text == "Cantaré ");
    }

    /// <summary>The suggestions take a moment: a second click meanwhile, on a word or not, is the one that counts.</summary>
    [AvaloniaTheory]
    [InlineData("grasia", "Agregar «grasia» al diccionario")]
    [InlineData("nueva", "Cortar")]
    public async Task Two_right_clicks_in_a_row_open_one_menu(string second, string row)
    {
        EcclesiaCastTheme.NameTextMenu(Application.Current!);
        var slow = new Slow(PlatformServices.Spelling!);
        PlatformServices.Spelling = slow;
        var box = Open("cancion grasia nueva");
        await Checked(box);
        box.Focus();
        var opened = new List<MenuFlyout> { (MenuFlyout)box.ContextFlyout! };
        box.PropertyChanged += (_, e) =>
        {
            if (e.Property == Control.ContextFlyoutProperty && e.NewValue is MenuFlyout menu && !opened.Contains(menu))
                opened.Add(menu);
        };

        ClickRight(box, 2);
        var first = SpellChecking.UnderlineOf(box)!.MenuOpening;
        ClickRight(box, box.Text!.IndexOf(second, StringComparison.Ordinal) + 2);
        slow.Ready.Set();
        await first;
        await SpellChecking.UnderlineOf(box)!.MenuOpening;
        ScreenBenchTests.Settle();

        Assert.Contains(row, Rows(Assert.Single(opened, m => m.IsOpen)));
        box.ContextFlyout!.Hide();
        ScreenBenchTests.Settle();
        Assert.Same(opened[0], box.ContextFlyout);
    }

    /// <summary>Its suggestions wait until the test says so.</summary>
    private sealed class Slow(ISpellChecker real) : ISpellChecker
    {
        public ManualResetEventSlim Ready { get; } = new();

        public event EventHandler? WordsChanged { add => real.WordsChanged += value; remove => real.WordsChanged -= value; }

        public IReadOnlyList<TextRange> Check(string text, TextRange range) => real.Check(text, range);

        public IReadOnlyList<string> Suggest(string word)
        {
            Ready.Wait(TimeSpan.FromSeconds(20));
            return real.Suggest(word);
        }

        public void Add(string word) => real.Add(word);
    }

    [AvaloniaFact]
    public async Task The_menu_key_opens_it_for_the_word_at_the_caret()
    {
        var box = Open("Cantaré una cancion");
        await Checked(box);
        box.Focus();
        box.CaretIndex = 15;
        box.RaiseEvent(new ContextRequestedEventArgs());
        await SpellChecking.UnderlineOf(box)!.MenuOpening;
        Assert.Equal("canción", Rows((MenuFlyout)box.ContextFlyout!)[0]);
        box.ContextFlyout!.Hide();
    }

    /// <summary>
    /// The box on the slide closes when it loses the focus: not to its own
    /// right click menu, with a doubtful word or without.
    /// </summary>
    [AvaloniaFact]
    public async Task Writing_on_the_slide_goes_on_after_the_menu()
    {
        var window = SongDesignerSample.Make().Window;
        window.Show();
        _windows.Add(window);
        ScreenBenchTests.Settle();
        var box = window.FindControl<TextBox>("InlineEditor")!;
        window.FindControl<Button>("NewSlideButton")!.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
        ScreenBenchTests.Settle();
        Assert.True(box.IsVisible);
        box.Text = "Una cancion nueva";
        await Checked(box);
        Assert.Equal("cancion", Marked(box));

        var menu = await RightClick(box, 7);
        Assert.True(box.IsVisible);
        Choose(menu, "canción");
        ScreenBenchTests.Settle();
        Assert.Equal("Una canción nueva", box.Text);
        Assert.True(box.IsVisible);
        Assert.True(box.IsFocused);

        // The copy and paste menu too.
        (await RightClick(box, 1)).Hide();
        ScreenBenchTests.Settle();
        Assert.True(box.IsVisible);
        Assert.True(box.IsFocused);
    }

    // ── Las medidas ──────────────────────────────────────────────

    /// <summary>
    /// The times of a long song and a long sermon, left in
    /// artifacts/ortografia.txt. The limits are far above them: a slow
    /// computer passes, checking on the screen's thread does not.
    /// </summary>
    [AvaloniaFact]
    public async Task A_long_song_and_a_long_sermon_do_not_hold_up_the_writing()
    {
        var report = new List<string>();
        var clock = Stopwatch.StartNew();
        HunspellWords.Open();
        report.Add($"Abrir el diccionario (fuera del hilo de la ventana): {clock.ElapsedMilliseconds} ms");

        foreach (var (name, text) in new[] { ("canción larga", LongSong()), ("sermón largo", LongSermon()) })
        {
            clock.Restart();
            var checker = PlatformServices.Spelling!;
            checker.Check("hola", new TextRange(0, 4));
            clock.Restart();
            var wrong = checker.Check(text, new TextRange(0, text.Length)).Count;
            var whole = clock.Elapsed.TotalMilliseconds;

            // The first one is not looked at: it pays for what is only done once.
            await Writing(text, enabled: true);
            var without = await Writing(text, enabled: false);
            var with = await Writing(text, enabled: true);
            without = Math.Min(without, await Writing(text, enabled: false));
            with = Math.Min(with, await Writing(text, enabled: true));
            report.Add($"{name}: {text.Length} letras, {SpellingText.Words(text).Count} palabras, {wrong} marcadas · "
                + $"revisarla entera (otro hilo) {whole:0.0} ms · escribir una letra {without:0.00} ms sin corrector, {with:0.00} ms con corrector");
            Assert.True(with - without < 30, report[^1]);
        }

        var folder = Path.Combine(TextFileTests.Root, "artifacts");
        Directory.CreateDirectory(folder);
        File.WriteAllLines(Path.Combine(folder, "ortografia.txt"), report);
    }

    /// <summary>The middle time of a letter in the middle of the text, with its frame drawn.</summary>
    private async Task<double> Writing(string text, bool enabled)
    {
        var box = Open(text, width: 600, enabled: enabled, height: 500);
        if (enabled)
            await Checked(box);
        box.Focus();
        box.CaretIndex = text.IndexOf(' ', text.Length / 2);
        var times = new List<double>();
        foreach (var letter in string.Concat(Enumerable.Repeat("alabansa ", 5)))
        {
            var clock = Stopwatch.StartNew();
            Type(box, letter.ToString());
            ScreenBenchTests.Settle();
            times.Add(clock.Elapsed.TotalMilliseconds);
        }

        times.Sort();
        return times[times.Count / 2];
    }

    private static string LongSong() => string.Join("\n\n", Enumerable.Range(1, 12).Select(i =>
        $"[Estrofa {i}]\nCantaré una cancion nueva al Señor\nporque grande es su misericordia\nmi corazón se alegra en ti\ny levantaré mis manos, Jehová"));

    private static string LongSermon() => string.Join("\n\n", Enumerable.Range(1, 150).Select(i =>
        $"{i}. La gracia de Dios nos alcanza cuando menos la esperamos, y por eso el apóstol les escribe a los hermanos "
        + "que no se cansen de hacer el bien. Miremos lo que dise el texto (Gálatas 6:9): a su tiempo vamos a cosechar, "
        + "si no nos desanimamos. ¿Qué significa eso para nosotros hoy, en nuestra casa y en nuestro trabajo?"));

    // ── La imagen del banco ──────────────────────────────────────

    [AvaloniaFact]
    public async Task The_song_editor_is_drawn_with_a_word_underlined()
    {
        var window = new SongEditorWindow(LibrarySamples.Song(), LibrarySamples.Themes());
        _windows.Add(window);
        window.Show();
        ScreenBenchTests.Settle();
        var box = window.FindControl<TextBox>("LyricsBox")!;
        box.Text = "[Coro]\nCantaré una cancion nueva\nal Señor de mi corazón\n\n[Estrofa 1]\nTu grasia me alcanzó, Jehová";
        await Checked(box);
        Assert.Equal("cancion|grasia", Marked(box));
        ScreenBenchTests.Save(window.CaptureRenderedFrame()!, "editor-cancion-ortografia");

        var menu = await RightClick(box, box.Text.IndexOf("cancion", StringComparison.Ordinal) + 3);
        ScreenBenchTests.Settle();
        ScreenBenchTests.Save(ScreenBenchTests.CaptureOf(((Control)menu.Items[0]!).FindAncestorOfType<MenuFlyoutPresenter>()!), "menu-ortografia");
        menu.Hide();
    }

    // ── Ayudas ───────────────────────────────────────────────────

    private TextBox Open(string text, double width = 400, bool enabled = true, double height = 120)
    {
        var box = new TextBox
        {
            Text = text, AcceptsReturn = true, TextWrapping = Avalonia.Media.TextWrapping.Wrap,
            Width = width, Height = height, FontSize = 14,
        };
        SpellChecking.SetEnabled(box, enabled);
        var window = new Window
        {
            Width = 640, Height = 640,
            Content = new StackPanel { Children = { box, new Button { Content = "Otro" } } },
        };
        _windows.Add(window);
        window.Show();
        ScreenBenchTests.Settle();
        return box;
    }

    private static void Type(TextBox box, string text) =>
        ((Window)TopLevel.GetTopLevel(box)!).KeyTextInput(text);

    /// <summary>What the timer would do, now.</summary>
    private static async Task Checked(TextBox box)
    {
        var underline = SpellChecking.UnderlineOf(box)!;
        await Until(() =>
        {
            _ = underline.CheckAsync();
            return underline.IsQuiet;
        });
        ScreenBenchTests.Settle();
    }

    private static async Task Until(Func<bool> done)
    {
        var clock = Stopwatch.StartNew();
        while (!done())
        {
            Assert.True(clock.Elapsed < TimeSpan.FromSeconds(20), "No llegó a pasar en 20 segundos.");
            await Task.Delay(5);
            Dispatcher.UIThread.RunJobs();
        }
    }

    private static string Marked(TextBox box) =>
        string.Join("|", SpellChecking.UnderlineOf(box)!.Shown.Select(m => box.Text!.Substring(m.Start, m.Length)));

    private static async Task<MenuFlyout> RightClick(TextBox box, int index, bool close = false)
    {
        ClickRight(box, index);
        await SpellChecking.UnderlineOf(box)!.MenuOpening;
        ScreenBenchTests.Settle();
        var menu = Assert.IsType<MenuFlyout>(box.ContextFlyout);
        Assert.True(menu.IsOpen);
        if (close)
        {
            menu.Hide();
            ScreenBenchTests.Settle();
        }

        return menu;
    }

    private static void ClickRight(TextBox box, int index)
    {
        var letters = box.GetVisualDescendants().OfType<TextPresenter>().Single();
        var word = letters.TextLayout.HitTestTextRange(index, 1).First();
        var window = (Window)TopLevel.GetTopLevel(box)!;
        TestMouse.Click(window, letters.TranslatePoint(word.Center, window)!.Value, MouseButton.Right);
    }

    private static List<string> Rows(MenuFlyout menu) => menu.Items.Select(row => row switch
    {
        Separator => "-",
        MenuItem { Header: TextBlock text } => text.Text!,
        MenuItem item => (string)item.Header!,
        _ => "?",
    }).ToList();

    private static void Choose(MenuFlyout menu, string row)
    {
        var item = menu.Items.OfType<MenuItem>().Single(i => (i.Header as TextBlock)?.Text == row);
        Assert.True(item.IsEnabled);
        item.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(MenuItem.ClickEvent));
        menu.Hide();
        ScreenBenchTests.Settle();
    }

    private static int RedPixels(TextBox box) => Red(box).Count;

    private static Rect RedArea(TextBox box)
    {
        var red = Red(box);
        Assert.NotEmpty(red);
        return new Rect(
            new Point(red.Min(p => p.X), red.Min(p => p.Y)),
            new Point(red.Max(p => p.X) + 1, red.Max(p => p.Y) + 1));
    }

    private static List<PixelPoint> Red(TextBox box)
    {
        // Only what goes over the letters: the edges of smoothed letters have red too.
        using var picture = ScreenBenchTests.CaptureOf(SpellChecking.UnderlineOf(box)!);
        using var frame = picture.Lock();
        var red = new List<PixelPoint>();
        unsafe
        {
            for (var y = 0; y < frame.Size.Height; y++)
            {
                var row = (byte*)frame.Address + y * frame.RowBytes;
                for (var x = 0; x < frame.Size.Width; x++)
                {
                    var bgr = frame.Format == Avalonia.Platform.PixelFormats.Bgra8888;
                    var (r, g, b) = (row[x * 4 + (bgr ? 2 : 0)], row[x * 4 + 1], row[x * 4 + (bgr ? 0 : 2)]);
                    if (r - g > 60 && r - b > 60)
                        red.Add(new PixelPoint(x, y));
                }
            }
        }

        return red;
    }
}
