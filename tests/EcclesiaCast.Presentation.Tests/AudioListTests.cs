using EcclesiaCast.Core.Audio;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Presentation.Tests;

/// <summary>
/// The list of audios of the Music tab (WPF's AudioList_PreviewKeyDown,
/// AudioList_PreviewMouseLeftButtonDown and the menu of each row, before):
/// both windows only say which key or row it was.
/// </summary>
public sealed class AudioListTests
{
    private const string Link = "https://www.youtube.com/watch?v=dQw4w9WgXcQ";

    private static string Headers(IReadOnlyList<MenuRow> rows) =>
        string.Join(" | ", rows.Select(r => r.Kind == MenuRowKind.Separator ? "—" : r.Header));

    private static AudioTrackItem File(string name) =>
        new(new AudioTrack { Id = 1, Name = name, Path = Path.Combine(Path.GetTempPath(), name + ".mp3") });

    // ── El menú de cada audio ────────────────────────────────────

    [Fact]
    public void A_file_can_be_played_shown_in_its_folder_moved_and_taken_out()
    {
        using var world = new ViewModelWorld();
        var vm = world.Build();
        var track = File("Pad en Re");

        var rows = MediaMenus.Audio(vm, track);

        Assert.Equal(
            // As in WPF, only what comes from YouTube has a line before its own rows.
            "Reproducir ahora | Reproducir en bucle sólo este | Mostrar en la carpeta | — | Subir | Bajar | — | Eliminar de la lista",
            Headers(rows));
        var items = rows.Where(r => r.Kind == MenuRowKind.Item).ToList();
        Assert.Equal(
            [vm.PlayAudioCommand, vm.PlayAudioLoopingCommand, vm.ShowAudioInFolderCommand,
             vm.MoveAudioItemUpCommand, vm.MoveAudioItemDownCommand, vm.RemoveAudioItemCommand],
            items.Select(r => r.Command));
        Assert.All(items, r => Assert.Same(track, r.CommandParameter));
    }

    [Fact]
    public void What_comes_from_YouTube_can_be_saved_and_its_link_copied()
    {
        using var world = new ViewModelWorld();
        var vm = world.Build();
        var track = new AudioTrackItem(new AudioTrack { Id = 2, Name = "Pad en Do", Path = Link });

        var rows = MediaMenus.Audio(vm, track);

        Assert.Equal(
            "Reproducir ahora | Reproducir en bucle sólo este | — | Guardar para usar sin internet | Copiar el link de YouTube | — | Subir | Bajar | — | Eliminar de la lista",
            Headers(rows));
        var save = rows.Single(r => r.Header == "Guardar para usar sin internet");
        Assert.Same(vm.SaveAudioItemCommand, save.Command);
        Assert.Equal("Baja el audio a la computadora: queda en su mismo lugar de la lista y funciona sin internet.", save.ToolTip);
    }

    [Fact]
    public void Without_yt_dlp_what_comes_from_YouTube_is_not_offered_to_be_saved()
    {
        using var world = new ViewModelWorld();
        var vm = world.Build(new AllFeatures(Feature.YouTubeTools));
        var track = new AudioTrackItem(new AudioTrack { Id = 2, Name = "Pad en Do", Path = Link });

        Assert.DoesNotContain(MediaMenus.Audio(vm, track), r => r.Header == "Guardar para usar sin internet");
        Assert.Contains(MediaMenus.Audio(vm, track), r => r.Header == "Copiar el link de YouTube");
    }

    // ── Las teclas y el doble clic ───────────────────────────────

    private static MainViewModel WithAudios(ViewModelWorld world)
    {
        foreach (var name in new[] { "Pad en Re", "Preludio" })
            world.Audios.Add(new AudioTrack { Name = name, Path = Path.Combine(Path.GetTempPath(), name + ".mp3") });
        return world.Build();
    }

    [Fact]
    public void Enter_plays_the_chosen_audio_and_without_one_goes_on()
    {
        using var world = new ViewModelWorld();
        var vm = WithAudios(world);
        vm.SelectedAudio = null;
        vm.StatusText = string.Empty;

        Assert.False(AudioListKeys.Press(vm, AudioListKey.Enter));
        Assert.Equal(string.Empty, vm.StatusText);

        vm.SelectedAudio = vm.AudioTracks[1];
        Assert.True(AudioListKeys.Press(vm, AudioListKey.Enter));
        // The test player never starts: what it says shows the audio was asked to play.
        Assert.Contains("no se puede reproducir", vm.StatusText);
    }

    [Fact]
    public void Supr_takes_the_chosen_audio_out_of_the_list()
    {
        using var world = new ViewModelWorld();
        var vm = WithAudios(world);
        vm.SelectedAudio = vm.AudioTracks.Single(t => t.Name == "Preludio");

        Assert.True(AudioListKeys.Press(vm, AudioListKey.Delete));

        Assert.Equal(["Pad en Re"], vm.AudioTracks.Select(t => t.Name));
    }

    [Fact]
    public void A_double_click_plays_the_audio_under_the_pointer()
    {
        using var world = new ViewModelWorld();
        var vm = WithAudios(world);
        vm.StatusText = string.Empty;

        AudioListKeys.DoubleClick(vm, vm.AudioTracks[0]);

        Assert.Contains("no se puede reproducir", vm.StatusText);
    }
}
