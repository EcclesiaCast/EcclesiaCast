using System.Text.RegularExpressions;
using System.Xml.Linq;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using EcclesiaCast.Desktop.Controls;
using EcclesiaCast.ScreenSamples;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>
/// Every button, text and tooltip of WPF's media bar, of the frame of the text
/// tools and of the Music tab is in the Mac's (batch 21b), save what does not
/// go on the Mac, named here with the reason.
/// </summary>
public sealed partial class MainWindowTests
{
    /// <summary>The texts of WPF that the Mac leaves out on purpose, and why.</summary>
    private static readonly IReadOnlyDictionary<string, string> NotOnTheMac = new Dictionary<string, string>
    {
        // «Spotify u otro reproductor»: las teclas multimedia de Windows (Feature.NowPlaying).
        ["SPOTIFY U OTRO REPRODUCTOR"] = "Windows",
        // En la Mac no hay «volumen de Windows».
        ["Volumen de los audios: no cambia el del video ni el de Windows"] = "Mac",
        // No es de la Mac: en las dos ventanas el código lo cambia por su nombre, «Placas de nombre».
        ["Placas"] = "las dos",
    };

    /// <summary>
    /// The texts of the parts of WPF's Music tab the Mac does not have: all
    /// from «SPOTIFY U OTRO REPRODUCTOR» on. YouTube's search, between the
    /// player and Spotify, is on the Mac since batch 24b.
    /// </summary>
    private static HashSet<string> WindowsOnlyMusic(XElement music)
    {
        XNamespace x = "http://schemas.microsoft.com/winfx/2006/xaml";
        var player = music.Descendants().First(e => (string?)e.Attribute(x + "Name") == "AudioPlayerPanel");
        return player.ElementsAfterSelf()
            .SkipWhile(e => (string?)e.Attribute("Text") != "SPOTIFY U OTRO REPRODUCTOR")
            .SelectMany(WrittenTexts).ToHashSet();
    }

    [AvaloniaFact]
    public void The_media_bar_the_tools_and_Music_have_every_text_of_WPF()
    {
        XNamespace wpfSpace = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";
        XNamespace x = "http://schemas.microsoft.com/winfx/2006/xaml";
        var window = WpfWindow();
        var media = window.Descendants(wpfSpace + "Border").First(b => (string?)b.Attribute(x + "Name") == "MediaPanel");
        var tools = window.Descendants(wpfSpace + "Border").First(b => (string?)b.Attribute(x + "Name") == "ToolsPanel");
        var frame = tools.Element(wpfSpace + "DockPanel")!.Elements(wpfSpace + "DockPanel").First();
        var music = tools.Descendants(wpfSpace + "ScrollViewer")
            .First(s => ((string?)s.Attribute("Visibility"))?.Contains("TabMusic") == true);
        var windowsOnly = WindowsOnlyMusic(music);
        Assert.NotEmpty(windowsOnly);
        var wpf = WrittenTexts(media).Concat(WrittenTexts(frame)).Concat(WrittenTexts(music))
            .Where(t => !windowsOnly.Contains(t) && !NotOnTheMac.ContainsKey(t))
            .Distinct().ToList();
        Assert.True(wpf.Count >= 50, "No se pudo leer la barra de medios y Música de MainWindow.xaml.");
        Assert.All(NotOnTheMac.Keys, t => Assert.Contains(t, WrittenTexts(media).Concat(WrittenTexts(frame)).Concat(WrittenTexts(music))));

        using var open = new OpenWindow();
        var ours = new HashSet<string>();
        void Collect()
        {
            ScreenBenchTests.Settle();
            foreach (var root in new Control[] { open.Named<Border>("MediaPanel"), open.Named<Border>("ToolsPanel") })
            {
                foreach (var text in TextsOf(root))
                    ours.Add(Same(text));
                // A text with a drawn sign in the middle reads as one.
                foreach (var row in root.GetLogicalDescendants().OfType<StackPanel>())
                    ours.Add(Same(string.Concat(row.Children.OfType<TextBlock>().Select(t => t.Text))));
            }
        }

        MainWindowSamples.OpenMediaBar(open.Vm);
        MainWindowSamples.LoadAudio(open.Vm);
        // A result of YouTube in Música, so its row is made (its picture is not read).
        var read = WebThumbnail.Read;
        WebThumbnail.Read = (_, _) => Task.FromResult(Array.Empty<byte>());
        open.Vm.YouTubeMusicResults.Add(new Core.Media.YouTubeSearchResult("abc123def45", "Pad", "Canal", null));
        open.Named<RadioButton>("TabMusic").IsChecked = true;
        Collect();
        WebThumbnail.Read = read;
        MainWindowSamples.OpenEmptyMediaTab(open.Vm);
        Collect();

        var missing = wpf.Where(t => !ours.Contains(Same(t)) && !MacPending.Has(t)).ToList();
        Assert.True(missing.Count == 0, "Faltan: " + string.Join(" | ", missing));
    }

    /// <summary>
    /// The help of the Mac that stands for one of Windows says what the Mac
    /// has: no Explorer, no Windows volume, nothing to drag yet.
    /// </summary>
    [AvaloniaFact]
    public void The_Mac_does_not_speak_of_Windows_in_the_Music_tab()
    {
        using var open = new OpenWindow(mac: true);
        var texts = TextsOf(open.Named<MusicTab>("MusicBody")).ToList();

        Assert.DoesNotContain(texts, t => t.Contains("Windows") || t.Contains("Explorador"));
        Assert.Contains("Volumen de los audios: no cambia el del video ni el de la computadora", texts);
        // Audios can be dropped from the Finder (batch 22b), and it says so.
        Assert.Contains("Agregar audios (mp3, wav, m4a, ogg o flac). También se pueden arrastrar desde el Finder.", texts);
        // («Arrastrá acá tus audios…», with the list empty, and Windows' words are
        // checked against WPF in The_media_bar_the_tools_and_Music_have_every_text_of_WPF.)
    }

    /// <summary>Letters and numbers with single spaces: the signs and their gaps go.</summary>
    private static string Same(string text) => Regex.Replace(Plain(text), @"\s+", " ");
}
