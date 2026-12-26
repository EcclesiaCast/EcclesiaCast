using EcclesiaCast.Core.Localization;

namespace EcclesiaCast.Core.Updates;

/// <summary>A newer version the operator can install.</summary>
/// <param name="Version">The version, as people read it (1.0.0, no leading v).</param>
/// <param name="Notes">What it brings, already turned into plain text.</param>
/// <param name="Brief">The same, one short line per change (see <see cref="ReleaseNotesText.Brief"/>).</param>
public sealed record UpdateOffer(
    AppVersion Version,
    string Tag,
    bool IsPreRelease,
    string Notes,
    ReleaseAsset Installer,
    string Brief = "");

/// <summary>Which file of a release this system installs.</summary>
public enum UpdatePackage
{
    /// <summary>EcclesiaCast-X.Y.Z-setup.exe: the installer of Windows.</summary>
    WindowsInstaller,

    /// <summary>
    /// EcclesiaCast-X.Y.Z-mac-chip-apple.zip: the .app for Apple chips, packed
    /// with ditto by bundle.sh so it keeps its permissions and its signature.
    /// The .dmg beside it is the download for people, not for the update.
    /// </summary>
    MacAppleChipZip,
}

/// <summary>
/// Decides which release, if any, is worth offering. It looks only at the
/// list GitHub sent, so it needs neither internet nor windows to be tested.
/// </summary>
public static class UpdatePicker
{
    /// <summary>
    /// The newest release that is worth offering to someone running
    /// <paramref name="installed"/>, or null when there is none.
    /// </summary>
    /// <param name="skipped">
    /// The version the operator chose «Saltar esta versión» for. Only that
    /// exact version is hidden: skipping 1.0.1 does not hide 1.0.2. Null for a
    /// search the operator asked for by hand, which shows everything.
    /// </param>
    /// <param name="package">
    /// The file this system installs. A release without it is not offered
    /// here (a version published only for Windows says nothing to a Mac).
    /// </param>
    public static UpdateOffer? Choose(
        AppVersion installed, IEnumerable<ReleaseInfo> releases, AppVersion? skipped = null,
        UpdatePackage package = UpdatePackage.WindowsInstaller)
    {
        UpdateOffer? best = null;
        var newer = new List<(AppVersion Version, string Notes, string Brief)>();

        foreach (var release in releases)
        {
            if (release.IsDraft)
                continue;

            if (!AppVersion.TryParse(release.Tag, out var version))
                continue;

            // Someone on a stable version asked for stable ones only. Whoever
            // is testing betas gets the betas that follow and the 1.0 itself.
            var isPreRelease = release.IsPreRelease || version.IsPreRelease;
            if (isPreRelease && !installed.IsPreRelease)
                continue;

            if (version <= installed)
                continue;

            var notes = ReleaseNotesText.FromRelease(release.Body);
            var brief = ReleaseNotesText.BriefFromRelease(release.Body);

            // A version the operator skipped is not offered again, but what it
            // brought is still new to them: its notes go into the next offer.
            if (skipped is not null && version == skipped)
            {
                newer.Add((version, notes, brief));
                continue;
            }

            var installer = FindInstaller(release, package);
            if (installer is null)
                continue;

            newer.Add((version, notes, brief));
            if (best is null || version > best.Version)
                best = new UpdateOffer(version, release.Tag, isPreRelease, notes, installer, brief);
        }

        return best is null
            ? null
            : best with
            {
                Notes = AccumulatedNotes(best, newer.Select(n => (n.Version, n.Notes)).ToList(), best.Notes),
                Brief = AccumulatedNotes(best, newer.Select(n => (n.Version, n.Brief)).ToList(), best.Brief),
            };
    }

    /// <summary>
    /// What every version between the installed one and the offered one
    /// brings, newest first, so skipping a few versions loses nothing. With a
    /// single version it is just that version's notes.
    /// </summary>
    private static string AccumulatedNotes(UpdateOffer offer, List<(AppVersion Version, string Notes)> newer, string own)
    {
        var included = newer
            .Where(n => n.Version <= offer.Version && n.Notes.Length > 0)
            .OrderByDescending(n => n.Version)
            .ToList();

        if (included.Count <= 1)
            return included.Count == 1 ? included[0].Notes : own;

        return string.Join(
            "\n\n",
            included.Select(n => Say.F("Versión {0}\n\n{1}", n.Version, n.Notes)));
    }

    /// <summary>
    /// The file to install: EcclesiaCast-&lt;version&gt;-setup.exe on Windows,
    /// EcclesiaCast-&lt;version&gt;-mac-chip-apple.zip on a Mac. It also has to
    /// be fetched over https, so a damaged answer cannot send the program to
    /// download from somewhere in the clear.
    /// </summary>
    private static ReleaseAsset? FindInstaller(ReleaseInfo release, UpdatePackage package)
    {
        var ending = package == UpdatePackage.MacAppleChipZip ? "-mac-chip-apple.zip" : "-setup.exe";
        return release.Assets.FirstOrDefault(asset =>
            asset.Name.StartsWith("EcclesiaCast-", StringComparison.OrdinalIgnoreCase)
            && asset.Name.EndsWith(ending, StringComparison.OrdinalIgnoreCase)
            && Uri.TryCreate(asset.DownloadUrl, UriKind.Absolute, out var url)
            && url.Scheme == Uri.UriSchemeHttps);
    }
}
