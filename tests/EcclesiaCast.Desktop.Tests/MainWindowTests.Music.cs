using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.VisualTree;
using EcclesiaCast.Desktop.Controls;
using EcclesiaCast.Desktop.Platform;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;
using EcclesiaCast.ScreenSamples;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>The Music tab of the text tools (batch 21b), with a mouse and keys in memory.</summary>
public sealed partial class MainWindowTests
{
    private static MusicTab MusicOf(OpenWindow open) => open.Named<MusicTab>("MusicBody");

    private static T InMusic<T>(OpenWindow open, string name) where T : Control =>
        MusicOf(open).FindControl<T>(name) ?? throw new InvalidOperationException(name + " is not in the Music tab");

    /// <summary>The window with the Music tab chosen and the sample's second audio loaded.</summary>
    private static OpenWindow WithMusic(Presentation.Platform.IPlatformInfo? platform = null, bool mac = false)
    {
        var open = new OpenWindow(platform: platform, mac: mac);
        MainWindowSamples.LoadAudio(open.Vm);
        Click(open, open.Named<RadioButton>("TabMusic"));
        ScreenBenchTests.Settle();
        return open;
    }

    [AvaloniaFact]
    public void Music_shows_the_list_of_audios_with_the_loaded_one_marked()
    {
        using var open = WithMusic();

        Assert.True(MusicOf(open).IsVisible);
        var list = InMusic<ListBox>(open, "AudioList");
        Assert.Equal(MainWindowSamples.AudioNames, open.Vm.AudioTracks.Select(t => t.Name));
        var marks = Enumerable.Range(0, open.Vm.AudioTracks.Count)
            .Select(i => RowOf(list, i).GetVisualDescendants().OfType<TextBlock>().Single(t => t.Name == "CurrentMark"))
            .ToList();
        Assert.Equal([false, true, false], marks.Select(m => m.Classes.Contains("current")));
        Assert.False(InMusic<StackPanel>(open, "AudioEmptyText").IsVisible);

        // The other tabs have no body yet (batch 21c): the Music one goes away.
        Click(open, open.Named<RadioButton>("TabQuick"));
        Assert.False(MusicOf(open).IsVisible);
    }

    [AvaloniaFact]
    public void On_the_Mac_YouTube_is_searched_and_saved_as_on_Windows()
    {
        // With yt-dlp (batch 24b) 💾 and the search of YouTube are there.
        using var mac = WithMusic(new AvaloniaPlatformInfo());
        Assert.True(InMusic<Button>(mac, "AudioSaveButton").IsVisible);
        Assert.True(InMusic<StackPanel>(mac, "YouTubeMusicBlock").IsVisible);

        using var windows = WithMusic();
        Assert.True(InMusic<Button>(windows, "AudioSaveButton").IsVisible);
        Assert.True(InMusic<StackPanel>(windows, "YouTubeMusicBlock").IsVisible);
    }

    [AvaloniaFact]
    public void Without_yt_dlp_nothing_of_YouTube_is_offered_in_Music()
    {
        using var open = WithMusic(new WithoutFeature(Presentation.Platform.Feature.YouTubeTools));
        Assert.False(InMusic<Button>(open, "AudioSaveButton").IsVisible);
        Assert.False(InMusic<StackPanel>(open, "YouTubeMusicBlock").IsVisible);
    }

    [AvaloniaFact]
    public void The_results_of_YouTube_show_with_their_buttons_and_the_pads_search()
    {
        var read = WebThumbnail.Read;
        WebThumbnail.Read = (_, _) => Task.FromResult(Array.Empty<byte>());
        try
        {
            using var open = WithMusic();
            Assert.False(InMusic<StackPanel>(open, "YouTubeMusicResultsPanel").IsVisible);
            Assert.NotEmpty(InMusic<ItemsControl>(open, "PadKeyButtons").GetLogicalDescendants().OfType<Button>());

            open.Vm.YouTubeMusicResults.Add(new Core.Media.YouTubeSearchResult("abc123def45", "Pad en Re", "Canal", TimeSpan.FromMinutes(4)));
            ScreenBenchTests.Settle();

            Assert.True(InMusic<StackPanel>(open, "YouTubeMusicResultsPanel").IsVisible);
            var row = InMusic<ItemsControl>(open, "YouTubeMusicResultList").GetLogicalDescendants().OfType<Button>().ToList();
            Assert.Equal(["Escuchar", "Sumar a la lista", "Guardar"], row.Select(b => AutomationProperties.GetName(b)));
            Assert.Same(open.Vm.ListenYouTubeResultCommand, row[0].Command);
            Assert.Same(open.Vm.SaveYouTubeResultCommand, row[2].Command);
            Assert.Contains("Pad en Re", TextsOf(InMusic<ItemsControl>(open, "YouTubeMusicResultList")));
        }
        finally
        {
            WebThumbnail.Read = read;
        }
    }

    [AvaloniaFact]
    public void A_click_on_the_title_folds_the_list_and_its_player_and_another_opens_them()
    {
        using var open = WithMusic();
        var title = InMusic<TextBlock>(open, "AudioTitle");
        var before = title.Text;

        Click(open, title);

        Assert.True(open.Window.Layout.AudioListCollapsed);
        Assert.False(InMusic<Border>(open, "AudioListBox").IsVisible);
        Assert.False(InMusic<StackPanel>(open, "AudioButtons").IsVisible);
        Assert.False(InMusic<StackPanel>(open, "AudioPlayerPanel").IsVisible);
        Assert.NotEqual(before, title.Text);

        Click(open, title);

        Assert.False(open.Window.Layout.AudioListCollapsed);
        Assert.True(InMusic<Border>(open, "AudioListBox").IsVisible);
        Assert.Equal(before, title.Text);
    }

    [AvaloniaFact]
    public void The_menu_of_an_audio_has_the_shared_rows()
    {
        using var open = WithMusic();
        var track = open.Vm.AudioTracks[0];
        var list = InMusic<ListBox>(open, "AudioList");

        RowOf(list, 0).RaiseEvent(new ContextRequestedEventArgs());
        Dispatcher.UIThread.RunJobs();

        var menu = MusicOf(open).OpenMenu!;
        Assert.True(menu.IsOpen);
        var shared = MediaMenus.Audio(open.Vm, track);
        Assert.Equal(
            shared.Where(r => r.Kind == MenuRowKind.Item).Select(r => r.Header),
            menu.Items.OfType<MenuItem>().Select(m => m.Header as string ?? ((TextBlock)m.Header!).Text));
        Assert.All(menu.Items.OfType<MenuItem>(), m => Assert.Same(track, m.CommandParameter));
        menu.Close();
    }

    [AvaloniaFact]
    public void In_the_list_Enter_plays_the_chosen_audio_and_Supr_takes_it_out()
    {
        using var open = WithMusic();
        var list = InMusic<ListBox>(open, "AudioList");
        Click(open, RowOf(list, 2));
        Assert.Same(open.Vm.AudioTracks[2], open.Vm.SelectedAudio);
        open.Vm.StatusText = string.Empty;

        Press(open, PhysicalKey.Enter);
        // The test player never starts: what it says shows the audio was asked to play.
        Assert.Contains("no se puede reproducir", open.Vm.StatusText);

        Press(open, PhysicalKey.Delete);
        Assert.Equal(MainWindowSamples.AudioNames.Take(2), open.Vm.AudioTracks.Select(t => t.Name));
    }

    [AvaloniaFact]
    public void A_double_click_on_an_audio_plays_it()
    {
        using var open = WithMusic();
        var list = InMusic<ListBox>(open, "AudioList");
        var at = Middle(open, RowOf(list, 0));
        open.Vm.StatusText = string.Empty;

        open.Window.MouseDown(at, MouseButton.Left);
        open.Window.MouseUp(at, MouseButton.Left);
        open.Window.MouseDown(at, MouseButton.Left);
        open.Window.MouseUp(at, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();

        Assert.Contains("no se puede reproducir", open.Vm.StatusText);
    }
}
