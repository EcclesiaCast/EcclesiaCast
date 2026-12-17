using EcclesiaCast.Core.Media;

namespace EcclesiaCast.Core.Logos;

/// <summary>
/// The EcclesiaCast logo with its name, which every installation gets once
/// (tanda Q de la 1.6.1, rule changed in tanda S): new ones and the ones that
/// update, whatever logos they already have. It comes in last in the list and
/// does not take the place of the chosen logo. Deleted, it does not come back.
/// </summary>
public static class DefaultLogo
{
    /// <summary>
    /// Written once the logo was handed in under the current rule. Tanda Q used
    /// <see cref="OldOfferedKey"/> and wrote it even when the logo did not come
    /// in (the church had its own logos), so a new key is needed.
    /// </summary>
    public const string OfferedKey = "logo.default.added";

    /// <summary>Tanda Q's mark: written whether the logo came in or not.</summary>
    public const string OldOfferedKey = "logo.default.offered";

    public const string Name = "EcclesiaCast";

    /// <summary>The picture's name in the program's data folder.</summary>
    public const string FileName = "logo-ecclesiacast.png";

    /// <summary>
    /// True when it has to come in now. Not when it was handed in under this
    /// rule (<paramref name="offered"/>), nor when tanda Q already handed it in:
    /// that rule copied the picture to the data folder only when it added the
    /// logo, and deleting a logo leaves the file, so
    /// <paramref name="pictureAlreadyCopied"/> tells it apart even if it was
    /// deleted since.
    /// </summary>
    public static bool ShouldAdd(string? offered, bool pictureAlreadyCopied) =>
        string.IsNullOrEmpty(offered) && !pictureAlreadyCopied;

    /// <summary>
    /// The logo for the picture at <paramref name="path"/>, last in the list.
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
            Order = orders.Count == 0 ? 0 : orders.Max() + 1,
        };
    }

    /// <summary>
    /// Whether the logo that just came in becomes the chosen one: only when no
    /// logo had been chosen yet (<paramref name="chosenId"/> is empty or names
    /// a logo that no longer exists).
    /// </summary>
    public static bool ShouldSelect(int? chosenId, IEnumerable<Logo> existing) =>
        chosenId is not { } id || existing.All(l => l.Id != id);
}
