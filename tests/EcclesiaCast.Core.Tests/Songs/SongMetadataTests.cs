using EcclesiaCast.Core.Songs;

namespace EcclesiaCast.Core.Tests.Songs;

public class SongMetadataTests
{
    [Theory]
    [InlineData("C", "C")]
    [InlineData("am", "Am")]
    [InlineData("F#", "F#")]
    [InlineData("Bbm", "Bbm")]
    [InlineData("not-a-key", null)]
    public void Normalizes_keys(string value, string? expected) =>
        Assert.Equal(expected, SongMetadata.NormalizeKey(value));

    [Theory]
    [InlineData("4/4", "4/4")]
    [InlineData("6/8", "6/8")]
    [InlineData("12/16", "12/16")]
    [InlineData("7/3", null)]
    public void Normalizes_time_signatures(string value, string? expected) =>
        Assert.Equal(expected, SongMetadata.NormalizeTimeSignature(value));

    [Theory]
    [InlineData("92", 92)]
    [InlineData("19", null)]
    [InlineData("301", null)]
    public void Validates_bpm(string value, int? expected) =>
        Assert.Equal(expected, SongMetadata.NormalizeBpm(value));

    [Fact]
    public void Normalizes_scale_modes()
    {
        Assert.Equal(SongModes.Dorian, SongModes.Normalize("dorian"));
        Assert.Null(SongModes.Normalize("unknown"));
    }
}
