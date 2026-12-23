using EcclesiaCast.Core.Spelling;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Services;

namespace EcclesiaCast.Presentation.Tests;

/// <summary>The checker over a made-up dictionary.</summary>
public sealed class SpellCheckerTests : IDisposable
{
    private sealed class FewWords : ISpellingWords
    {
        public HashSet<string> Known { get; } = ["canción", "nueva"];
        public bool Knows(string word) => Known.Contains(word);
        public IEnumerable<string> Suggest(string word) => Enumerable.Range(0, 9).Select(i => word + i / 2);
        public void Learn(string word) => Known.Add(word);
    }

    private readonly string _folder = Path.Combine(Path.GetTempPath(), "ec-corrector-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_folder))
            Directory.Delete(_folder, recursive: true);
    }

    private static TextRange All(string text) => new(0, text.Length);

    [Fact]
    public void The_dictionary_opens_with_the_first_word_and_only_once()
    {
        var opened = 0;
        var checker = new SpellChecker(() => { opened++; return new FewWords(); }, new ChurchDictionary(_folder));
        Assert.Empty(checker.Check("[Coro]\n", All("[Coro]\n")));
        Assert.Equal(0, opened);

        const string text = "canción nueva jubilosa a Jehová";
        Assert.Equal([new TextRange(14, 8)], checker.Check(text, All(text)));
        checker.Check(text, All(text));
        Assert.Equal(1, opened);
    }

    [Fact]
    public void An_added_word_is_known_at_once_and_the_next_time()
    {
        var checker = new SpellChecker(() => new FewWords(), new ChurchDictionary(_folder));
        var changes = 0;
        checker.WordsChanged += (_, _) => changes++;
        checker.Add("Maranata");
        Assert.Equal(1, changes);
        Assert.Empty(checker.Check("Maranata", All("Maranata")));

        var next = new SpellChecker(() => new FewWords(), new ChurchDictionary(_folder));
        Assert.Empty(next.Check("Maranata", All("Maranata")));
    }

    [Fact]
    public void Six_suggestions_at_most_and_none_twice() =>
        Assert.Equal(["x0", "x1", "x2", "x3", "x4"],
            new SpellChecker(() => new FewWords(), new ChurchDictionary(_folder)).Suggest("x"));

    private sealed class NoSuggestions : ISpellingWords
    {
        public bool Knows(string word) => false;
        public IEnumerable<string> Suggest(string word) => throw new InvalidOperationException("no");
        public void Learn(string word) { }
    }

    /// <summary>The right click menu, with its copy and paste, waits for them.</summary>
    [Fact]
    public void Suggestions_that_fail_are_none() =>
        Assert.Empty(new SpellChecker(() => new NoSuggestions(), new ChurchDictionary(_folder)).Suggest("x"));

    [Fact]
    public void Without_a_dictionary_nothing_is_marked()
    {
        var tries = 0;
        var checker = new SpellChecker(() => { tries++; throw new IOException("no"); }, new ChurchDictionary(_folder));
        Assert.Empty(checker.Check("cualqier", All("cualqier")));
        Assert.Empty(checker.Check("cualqier", All("cualqier")));
        Assert.Empty(checker.Suggest("cualqier"));
        Assert.Equal(1, tries);
    }

    [Fact]
    public void A_list_another_program_had_for_a_moment_is_read_later()
    {
        var own = new ChurchDictionary(_folder);
        own.Add("Maranata");
        var checker = new SpellChecker(() => new FewWords(), own);
        var changes = 0;
        checker.WordsChanged += (_, _) => changes++;
        using (new FileStream(own.Path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            Assert.Single(checker.Check("Maranata", All("Maranata")));
            Assert.Single(checker.Check("Maranata", All("Maranata")));
        }

        Assert.Equal(0, changes);
        Assert.Empty(checker.Check("Maranata", All("Maranata")));
        checker.Check("Maranata", All("Maranata"));
        // Told once: the boxes that had it marked look again.
        Assert.Equal(1, changes);
    }

    [Fact]
    public void A_list_that_cannot_be_read_leaves_the_dictionary_working()
    {
        // A folder where the file should be.
        Directory.CreateDirectory(Path.Combine(_folder, ChurchDictionary.FileName));
        var checker = new SpellChecker(() => new FewWords(), new ChurchDictionary(_folder));
        var changes = 0;
        checker.WordsChanged += (_, _) => changes++;
        Assert.Single(checker.Check("canción nuva", All("canción nuva")));
        checker.Add("nuva");
        Assert.Equal(0, changes);
        Assert.Single(checker.Check("canción nuva", All("canción nuva")));
    }
}
