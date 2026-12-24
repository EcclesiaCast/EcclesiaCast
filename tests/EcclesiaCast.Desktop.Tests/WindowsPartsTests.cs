using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.Threading;
using EcclesiaCast.Desktop.Controls;
using EcclesiaCast.Desktop.Platform;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.Strings;
using EcclesiaCast.Presentation.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>What only Windows gives the program (batch 28t), with pretend parts.</summary>
[Collection("Programa")]
public sealed class WindowsPartsTests
{
    [AvaloniaFact]
    public void Without_the_parts_of_Windows_nothing_of_them_is_there()
    {
        using var program = new ProgramTests.TestProgram();

        Assert.Null(PlatformServices.Decks);
        var here = new AvaloniaPlatformInfo();
        Assert.False(here.IsAvailable(Feature.PowerPoint));
    }

    [AvaloniaFact]
    public void PowerPoint_brought_by_the_system_is_used_one_at_a_time()
    {
        var parts = new SystemParts { Decks = new NoDecks(), Documents = new NoDocuments() };
        using var program = new ProgramTests.TestProgram(parts);

        Assert.IsType<QueuedDecks>(PlatformServices.Decks);
        Assert.Same(parts.Documents, PlatformServices.Documents);
        Assert.True(new AvaloniaPlatformInfo(parts).IsAvailable(Feature.PowerPoint));
    }

    [AvaloniaFact]
    public void The_other_player_listens_only_while_it_is_seen_and_its_buttons_reach_it()
    {
        var player = new FakePlayer();
        var panel = new NowPlayingPanel(player);
        var box = new Border { Child = panel, IsVisible = false };
        var window = new Window { Content = box };
        window.Show();
        try
        {
            panel.Sync();
            Assert.False(player.Listening);

            box.IsVisible = true;
            panel.Sync();
            Assert.True(player.Listening);
            Assert.Equal(Textos.Musica_Sonando_Nada, Named<TextBlock>(panel, "TrackTitle").Text);
            Assert.False(Named<DockPanel>(panel, "TimeRow").IsVisible);

            player.Play(new PlayingTrack("Cuán grande", "Coro", "Spotify", null));
            Dispatcher.UIThread.RunJobs();
            panel.Sync();
            Assert.Equal("Cuán grande", Named<TextBlock>(panel, "TrackTitle").Text);
            Assert.Equal("1:05", Named<TextBlock>(panel, "PositionText").Text);
            Assert.Equal("⏸", Named<Button>(panel, "PlayPauseButton").Content);

            foreach (var name in new[] { "PreviousButton", "PlayPauseButton", "NextButton", "VolumeDownButton", "VolumeUpButton", "MuteButton" })
                Named<Button>(panel, name).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert.Equal(["anterior", "pausa", "siguiente", "Down", "Up", "Mute"], player.Pressed);

            box.IsVisible = false;
            panel.Sync();
            Assert.False(player.Listening);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Without_a_player_of_the_system_the_Music_tab_has_nothing_of_it()
    {
        var tab = new MusicTab();
        tab.AttachNowPlaying(null);

        Assert.Null(Named<ContentControl>(tab, "NowPlayingSlot").Content);
        tab.AttachNowPlaying(new FakePlayer());
        Assert.IsType<NowPlayingPanel>(Named<ContentControl>(tab, "NowPlayingSlot").Content);
        Assert.True(new AvaloniaPlatformInfo(new SystemParts { NowPlaying = new FakePlayer() }).IsAvailable(Feature.NowPlaying));
        Assert.False(new AvaloniaPlatformInfo().IsAvailable(Feature.NowPlaying));
    }

    private static T Named<T>(Control root, string name) where T : Control => root.FindControl<T>(name)!;

    private sealed class FakePlayer : INowPlaying
    {
        public event EventHandler? Changed;

        public bool Listening { get; private set; }

        public List<string> Pressed { get; } = [];

        public PlayingTrack? Track { get; private set; }

        public void Play(PlayingTrack track)
        {
            Track = track;
            Changed?.Invoke(this, EventArgs.Empty);
        }

        public void Start() => Listening = true;

        public void Stop() => Listening = false;

        public PlayingProgress? Progress() =>
            Track is null ? null : new PlayingProgress(TimeSpan.FromSeconds(65), TimeSpan.FromMinutes(4), Playing: true);

        public Task PreviousAsync() => Press("anterior");

        public Task PlayPauseAsync() => Press("pausa");

        public Task NextAsync() => Press("siguiente");

        public void ChangeVolume(ComputerVolume change) => Pressed.Add(change.ToString());

        private Task Press(string what)
        {
            Pressed.Add(what);
            return Task.CompletedTask;
        }
    }

    private sealed class NoDecks : IDeckConverter
    {
        public bool IsInstalled => false;

        public string? ToPdf(string deckPath, CancellationToken cancel = default) => null;

        public IReadOnlyList<string?>? ToPptx(IReadOnlyList<string> deckPaths, CancellationToken cancel = default) => null;
    }

    private sealed class NoDocuments : IDocumentRenderer
    {
        public Task<IRenderableDocument> OpenAsync(string pdfPath) => throw new NotSupportedException();
    }
}
