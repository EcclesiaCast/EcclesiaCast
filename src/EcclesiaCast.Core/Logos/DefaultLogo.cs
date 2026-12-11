using EcclesiaCast.Core.Media;

namespace EcclesiaCast.Core.Logos;

/// <summary>
/// The EcclesiaCast logo with its name, which every installation brings (tanda
/// Q de la 1.6.1): new ones, and the ones that update without a logo of their
/// own. It is offered once: deleted, it does not come back.
/// </summary>
public static class DefaultLogo
{
    /// <summary>Written the first time it is looked at, whether it came in or not.</summary>
    public const string OfferedKey = "logo.default.offered";

    public const string Name = "EcclesiaCast";

    /// <summary>The picture's name in the program's data folder.</summary>
    public const string FileName = "logo-ecclesiacast.png";

    /// <summary>
    /// True when it has to come in now: it was never offered and the church has
    /// no logo of its own, a picture or a video. A text logo does not count:
    /// the starter one («Bienvenidos») is in almost every installation.
    /// </summary>
    public static bool ShouldAdd(string? offered, IEnumerable<Logo> existing) =>
        string.IsNullOrEmpty(offered)
        && !existing.Any(l => l.Kind is LogoKind.Image or LogoKind.Video && !string.IsNullOrWhiteSpace(l.Path));

    /// <summary>
    /// The logo for the picture at <paramref name="path"/>, first in the list.
    /// The picture is the whole 1920×1080 screen with the logo in the middle
    /// and a clear background, so it fits as it is over the usual dark colour.
    /// </summary>
    public static Logo Create(string path, IEnumerable<Logo> existing)
    {
        var orders = existing.Select(l => l.Order).ToList();
        return new Logo
        {
            Name = Name,
            Kind = LogoKind.Image,
            Path = path,
            Scaling = MediaScaling.Fit,
            Order = orders.Count == 0 ? 0 : orders.Min() - 1,
        };
    }
}
