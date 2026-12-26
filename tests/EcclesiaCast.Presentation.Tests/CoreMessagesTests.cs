using System.Text.Json;
using System.Text.RegularExpressions;
using EcclesiaCast.Core.Localization;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Core.Themes;
using EcclesiaCast.Presentation.Strings;

namespace EcclesiaCast.Presentation.Tests;

[Collection("language")]
public partial class CoreMessagesTests
{
    [GeneratedRegex("""Say\.[TF]\(\s*(?<first>"(?:[^"\\]|\\.)*")(?<rest>(?:\s*\+\s*"(?:[^"\\]|\\.)*")*)""")]
    private static partial Regex Call();

    [GeneratedRegex("""
        "(?:[^"\\]|\\.)*"
        """)]
    private static partial Regex Literal();

    /// <summary>The card of a ready template says what it is and what choosing it does: both halves in the same language.</summary>
    [Fact]
    public void A_template_in_the_gallery_is_described_whole_in_the_language()
    {
        IReadOnlyList<string> Templates() => [.. LookChoices.ForSong(SongThemeState.FollowsMain, SlideTheme.Fallback, SlideTheme.Fallback, [])
            .Where(c => c.Kind == LookKind.Preset).Select(c => c.Description)];

        var spanish = Templates();
        try
        {
            UiLanguage.Apply("en");
            var english = Templates();
            Assert.Equal(ThemePresets.All.Count, english.Count);
            Assert.All(ThemePresets.All.Zip(english), t => Assert.False(t.Second.StartsWith(t.First.Description, StringComparison.Ordinal), t.Second));
        }
        finally
        {
            UiLanguage.Apply("es");
        }

        Assert.Equal(spanish, Templates());
    }

    /// <summary>A message with no text in Textos.resx would stay in Spanish in every language.</summary>
    [Fact]
    public void Every_message_of_Core_Data_and_the_platforms_has_its_translations()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "EcclesiaCast.slnx")))
            folder = folder.Parent;

        var messages = Directory.GetDirectories(Path.Combine(folder!.FullName, "src"))
            .Where(d => Path.GetFileName(d) is var name && (name.EndsWith(".Core", StringComparison.Ordinal)
                || name.EndsWith(".Data", StringComparison.Ordinal) || name == "EcclesiaCast.Desktop.Windows" || name.Contains(".Platform.", StringComparison.Ordinal)))
            .SelectMany(d => Directory.GetFiles(d, "*.cs", SearchOption.AllDirectories))
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .SelectMany(f => Call().Matches(File.ReadAllText(f)))
            .Select(m => string.Concat(Literal().Matches(m.Groups["first"].Value + m.Groups["rest"].Value)
                .Select(l => JsonSerializer.Deserialize<string>(l.Value))))
            .Distinct()
            .ToList();
        Assert.True(messages.Count > 150, $"{messages.Count} mensajes");

        try
        {
            UiLanguage.Apply("en");
            Assert.All(messages, message => Assert.NotNull(Say.Translator!(message)));
            Assert.Equal("This Bible does not include the book Ruth.", Say.F("Esta Biblia no trae el libro {0}.", "Ruth"));
            Assert.Equal("A text nobody translated", Say.T("A text nobody translated"));
        }
        finally
        {
            UiLanguage.Apply("es");
        }
    }
}
