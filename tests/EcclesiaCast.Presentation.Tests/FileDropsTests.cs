using EcclesiaCast.Presentation.Services;

namespace EcclesiaCast.Presentation.Tests;

/// <summary>Where files dropped from the Explorer or the Finder are taken (batch 22b), for both windows.</summary>
public sealed class FileDropsTests
{
    [Fact]
    public void The_list_of_audios_takes_a_drop_with_at_least_one_audio()
    {
        Assert.True(FileDrops.AudioListTakes(["a.mp3"]));
        Assert.True(FileDrops.AudioListTakes(["foto.png", "b.FLAC"]));
        Assert.False(FileDrops.AudioListTakes(["foto.png", "video.mp4"]));
        Assert.False(FileDrops.AudioListTakes([]));
        Assert.False(FileDrops.AudioListTakes(null));
    }

    [Fact]
    public void The_media_bar_takes_any_files_and_nothing_that_is_not_files()
    {
        Assert.True(FileDrops.MediaBarTakes(["video.mp4"]));
        Assert.True(FileDrops.MediaBarTakes(["notas.xyz"]));
        Assert.False(FileDrops.MediaBarTakes(null));
    }
}
