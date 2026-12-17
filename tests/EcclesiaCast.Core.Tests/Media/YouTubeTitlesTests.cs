using EcclesiaCast.Core.Media;

namespace EcclesiaCast.Core.Tests.Media;

/// <summary>
/// A YouTube video added to play over the internet showed «YouTube DctG4SabK9k»
/// instead of its title (pedido del 10/12, tanda K).
/// </summary>
public class YouTubeTitlesTests
{
    private static MediaItem Online(string id, string name) => new()
    {
        Name = name,
        Path = YouTubeUrl.WatchUrl(id),
        YouTubeId = id,
        Type = MediaType.YouTube,
    };

    [Fact]
    public void A_video_named_by_its_id_needs_its_title()
    {
        Assert.True(YouTubeTitles.NeedsTitle(Online("DctG4SabK9k", "YouTube DctG4SabK9k")));
        Assert.True(YouTubeTitles.NeedsTitle(Online("DctG4SabK9k", YouTubeTitles.Placeholder("DctG4SabK9k"))));
    }

    [Fact]
    public void A_name_the_operator_gave_is_left_alone()
    {
        Assert.False(YouTubeTitles.NeedsTitle(Online("DctG4SabK9k", "Anuncio retiro 2026")));
        Assert.False(YouTubeTitles.NeedsTitle(Online("DctG4SabK9k", "YouTube DctG4SabK9k (corto)")));
        // Another video's id is not this one's placeholder.
        Assert.False(YouTubeTitles.NeedsTitle(Online("DctG4SabK9k", "YouTube aaaaaaaaaaa")));
    }

    [Fact]
    public void Only_YouTube_videos_with_an_id()
    {
        var file = new MediaItem { Name = "YouTube DctG4SabK9k", Path = @"C:\v.mp4", Type = MediaType.Video, YouTubeId = "DctG4SabK9k" };
        Assert.False(YouTubeTitles.NeedsTitle(file));

        var noId = new MediaItem { Name = "YouTube ", Path = "x", Type = MediaType.YouTube };
        Assert.False(YouTubeTitles.NeedsTitle(noId));
    }

    [Fact]
    public void The_oembed_address_carries_the_watch_link()
    {
        var url = YouTubeTitles.OEmbedUrl("DctG4SabK9k");

        Assert.StartsWith("https://www.youtube.com/oembed?", url);
        Assert.Contains("format=json", url);
        Assert.Contains(Uri.EscapeDataString("https://www.youtube.com/watch?v=DctG4SabK9k"), url);
    }

    [Fact]
    public void Reads_the_title_of_an_oembed_answer()
    {
        const string json = """
            {"title":"Cuán grande es Él – En vivo","author_name":"Iglesia","type":"video","version":"1.0"}
            """;

        Assert.Equal("Cuán grande es Él – En vivo", YouTubeTitles.ParseOEmbed(json));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Not Found")]
    [InlineData("<html>Bad Request</html>")]
    [InlineData("""{"author_name":"x"}""")]
    [InlineData("""{"title":"   "}""")]
    [InlineData("""{"title":42}""")]
    [InlineData("[]")]
    public void No_title_when_the_answer_has_none(string? json) =>
        Assert.Null(YouTubeTitles.ParseOEmbed(json));

    [Theory]
    [InlineData("  Hola  ", "Hola")]
    [InlineData("Primera\nsegunda", "Primera segunda")]
    [InlineData("NA", null)]
    [InlineData("", null)]
    public void Cleans_a_title(string? raw, string? expected) =>
        Assert.Equal(expected, YouTubeTitles.Clean(raw));
}
