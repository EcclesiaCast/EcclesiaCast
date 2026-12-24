using EcclesiaCast.Desktop.Services;
using EcclesiaCast.Presentation.Platform;
using Xunit;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>A notice sounds with the system's sound for its kind, as in WPF.</summary>
public sealed class NoticeSoundTests
{
    [Fact]
    public void The_sound_handed_over_is_played_for_the_kind_of_the_notice()
    {
        var played = new List<NoticeKind>();
        Action<NoticeKind> windows = played.Add;

        Assert.Same(windows, AvaloniaNotices.SoundFor(windows));
        new AvaloniaNotices(windows).Sound(NoticeKind.Warning);

        Assert.Equal([NoticeKind.Warning], played);
    }

    [Fact]
    public void A_sound_that_fails_or_none_at_all_stops_nothing()
    {
        new AvaloniaNotices().Sound(NoticeKind.Error);
        new AvaloniaNotices(_ => throw new InvalidOperationException("sin placa de sonido")).Sound(NoticeKind.Error);
    }
}
