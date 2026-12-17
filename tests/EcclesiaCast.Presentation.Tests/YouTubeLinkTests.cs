using EcclesiaCast.Core.Media;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Services;

namespace EcclesiaCast.Presentation.Tests;

/// <summary>
/// 🔗, a video by its link (batch 24b): on Windows the operator picks between
/// playing it over the internet and downloading it, as always; on the Mac,
/// where YouTube cannot play over the internet, it is downloaded right away.
/// </summary>
public sealed class YouTubeLinkTests
{
    private const string Link = "https://www.youtube.com/watch?v=abc123def45";

    private sealed class Prompt : ITextPrompt
    {
        public int Choices { get; private set; }

        public int Answer { get; init; } = -1;

        public string? Ask(string title, string message, string initialValue = "") => Link;

        public int Choose(string title, string message, IReadOnlyList<string> options)
        {
            Choices++;
            return Answer;
        }

        public (int Index, bool Repeat) ChooseAndRemember(
            string title, string message, IReadOnlyList<string> options, string? rememberLabel) => (-1, false);

        public (string First, string Second)? AskTwo(
            string title, string firstLabel, string firstValue, string secondLabel, string secondValue) => null;

        public VersesRequest? AskVerses(string title, string message, VersesRequest start, bool withOptions,
            Func<string, string?, string?> problemOf, IReadOnlyList<string>? versions = null) => null;
    }

    private sealed class Downloads : IYouTubeDownloadDialog
    {
        public List<string> Asked { get; } = [];

        public string? Download(string videoId, string name)
        {
            Asked.Add(videoId);
            return null; // the download did not finish
        }
    }

    [Fact]
    public void On_Windows_the_operator_chooses_how_to_use_the_video()
    {
        using var world = new ViewModelWorld();
        var prompt = new Prompt { Answer = 0 };
        var download = new Downloads();
        var vm = world.Build(new AllFeatures(), prompt, download);

        vm.AddYouTubeLinkCommand.Execute(null);

        Assert.Equal(1, prompt.Choices);
        Assert.Empty(download.Asked);
        Assert.Contains(world.Media.GetAll(), m => m.Type == MediaType.YouTube && m.YouTubeId == "abc123def45");
    }

    [Fact]
    public void Where_YouTube_cannot_play_online_the_video_is_downloaded_without_asking()
    {
        using var world = new ViewModelWorld();
        var prompt = new Prompt();
        var download = new Downloads();
        var vm = world.Build(new AllFeatures(Feature.YouTubeLive, Feature.YouTubeBrowser), prompt, download);

        vm.AddYouTubeLinkCommand.Execute(null);

        Assert.Equal(0, prompt.Choices);
        Assert.Equal(["abc123def45"], download.Asked);
        // It failed: the entry stays, and the bar says how to download it later.
        Assert.Contains(world.Media.GetAll(), m => m.Type == MediaType.YouTube && m.YouTubeId == "abc123def45");
        Assert.Equal(
            "Se bajaron 0 de 1. Los que no, quedaron en «YouTube»: se bajan después con clic derecho → «Descargar para uso local».",
            vm.StatusText);
    }
}
