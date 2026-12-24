using EcclesiaCast.Core.Media;

namespace EcclesiaCast.Core.Tests.Media;

public class YouTubeDownloadFilesTests
{
    private const string Folder = @"C:\datos\youtube";

    [Fact]
    public void A_video_downloaded_before_is_found_by_its_id()
    {
        var files = new[]
        {
            Path.Combine(Folder, "Otro video [abc123XYZ_-].mp4"),
            Path.Combine(Folder, "Rescate - El legado [DctG4SabK9k].mp4"),
        };

        Assert.Equal(files[1], YouTubeDownloadFiles.AlreadyDownloaded(files, "DctG4SabK9k"));
    }

    [Fact]
    public void With_several_qualities_of_a_video_the_tallest_is_taken()
    {
        var files = new[]
        {
            Path.Combine(Folder, "Rescate [DctG4SabK9k].mp4"),
            Path.Combine(Folder, "Rescate (360p) [DctG4SabK9k].mp4"),
            Path.Combine(Folder, "Rescate (1080p) [DctG4SabK9k].mp4"),
            Path.Combine(Folder, "Rescate (720p) [DctG4SabK9k].mp4"),
        };

        Assert.Equal(files[2], YouTubeDownloadFiles.AlreadyDownloaded(files, "DctG4SabK9k"));
    }

    [Fact]
    public void Half_downloads_and_unjoined_pieces_are_not_the_video()
    {
        var files = new[]
        {
            Path.Combine(Folder, "Rescate [DctG4SabK9k].mp4.part"),
            Path.Combine(Folder, "Rescate [DctG4SabK9k].f137.mp4"),
            Path.Combine(Folder, "Rescate [DctG4SabK9k].f140.m4a"),
            Path.Combine(Folder, "Rescate [DctG4SabK9k].mp4.ytdl"),
        };

        Assert.Null(YouTubeDownloadFiles.AlreadyDownloaded(files, "DctG4SabK9k"));
    }

    [Fact]
    public void Another_video_with_a_similar_id_is_not_taken()
    {
        var files = new[] { Path.Combine(Folder, "Algo [XDctG4SabK9k].mp4") };

        Assert.Null(YouTubeDownloadFiles.AlreadyDownloaded(files, "DctG4SabK9k"));
        Assert.Null(YouTubeDownloadFiles.AlreadyDownloaded(files, ""));
    }

    [Fact]
    public void A_downloaded_video_has_sound_though_the_YouTube_entry_came_in_silent()
    {
        var online = new MediaItem
        {
            Type = MediaType.YouTube,
            YouTubeId = "DctG4SabK9k",
            Behavior = MediaBehavior.Foreground,
            EndBehavior = VideoEndBehavior.Logo,
            Muted = true,
            Volume = 0,
        };

        var copy = YouTubeDownloadFiles.LocalCopyOf(online, Path.Combine(Folder, "Rescate [DctG4SabK9k].mp4"), "Anuncios");

        Assert.False(copy.Muted);
        Assert.Equal(100, copy.Volume);
        Assert.Equal(MediaType.Video, copy.Type);
        Assert.Equal("Rescate [DctG4SabK9k]", copy.Name);
        Assert.Equal("Anuncios", copy.Category);
        Assert.Equal((MediaBehavior.Foreground, VideoEndBehavior.Logo), (copy.Behavior, copy.EndBehavior));
    }

    [Fact]
    public void A_downloaded_video_keeps_the_volume_chosen_for_the_YouTube_one() =>
        Assert.Equal(60, YouTubeDownloadFiles.LocalCopyOf(
            new MediaItem { Type = MediaType.YouTube, Volume = 60 }, Path.Combine(Folder, "x [id].mp4"), "Videos").Volume);
}
