using System.Reflection;
using EcclesiaCast.Core.Updates;

namespace EcclesiaCast.Presentation.Services;

/// <summary>What the program says about itself: shown by the loading screen and "Acerca de".</summary>
public static class AppInfo
{
    /// <summary>The version without the build suffix the SDK appends (1.0.0-beta.6+abc123 → 1.0.0-beta.6).</summary>
    public static string Version { get; } =
        typeof(AppInfo).Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()
            ?.InformationalVersion.Split('+')[0] ?? "?";

    /// <summary>
    /// A build made to develop the program, which has no business updating
    /// itself: a Debug build, or one whose version can not be read.
    /// </summary>
    public static bool IsDevelopmentBuild =>
#if DEBUG
        true;
#else
        InstalledVersion is null;
#endif

    /// <summary>The installed version, or null when <see cref="Version"/> does not read as one.</summary>
    public static AppVersion? InstalledVersion => AppVersion.TryParse(Version);

    /// <summary>
    /// The page where people can chip in: the «Donar» block of the website,
    /// which lists every option (PayPal, Mercado Pago), so new options need no
    /// program update. While it is empty the «Colaborar» entries stay hidden, so
    /// there is never a button that leads nowhere.
    /// </summary>
    public const string DonateUrl = "https://ecclesiacast.org/#donar";

    /// <summary>
    /// Set once the «Acerca de» of the very first start has been shown
    /// (<c>OneTimeNotice</c>), in both programs.
    /// </summary>
    public const string AboutSeenKey = "app.about.seen";

    /// <summary>Ayuda → «Guía de uso (en internet)», in both programs.</summary>
    public const string GuideUrl = "https://github.com/EcclesiaCast/EcclesiaCast/blob/main/docs/guia-de-uso.md";

    /// <summary>
    /// The site's guide «Cómo abrirlo en Mac» (moving it to Aplicaciones,
    /// «Abrir igualmente»). The update of the Mac sends there whoever runs the
    /// program from the .dmg or from Descargas. Batch 26 makes the page at
    /// exactly this address.
    /// </summary>
    public const string MacGuideUrl = "https://ecclesiacast.org/mac.html";

    /// <summary>The site's home, with the download buttons.</summary>
    public const string DownloadPageUrl = "https://ecclesiacast.org/";

    /// <summary>
    /// The pack of extra backgrounds, an asset of a GitHub release that is not a
    /// version of the program, and its SHA-256: only that exact file is accepted.
    /// A new pack means a new release, a new address and a new hash here.
    /// </summary>
    public const string BackgroundPackUrl =
        "https://github.com/EcclesiaCast/EcclesiaCast/releases/download/fondos-extra-1/EcclesiaCast-fondos-extra.zip";

    public const string BackgroundPackSha256 = "f9895baadfec4179972ba5b3b452c5331a1b4d9f7e484b3c97d366afad159236";

    /// <summary>
    /// The list of Bibles the program offers to download (Biblia → 📥 → «Bajar
    /// Biblias de internet…»; see <see cref="EcclesiaCast.Core.Bible.BibleCatalog"/>).
    /// The Bibles live next to it, in the Cloudflare R2 bucket
    /// «ecclesiacast-biblias», served through its public r2.dev address. If it
    /// is ever left empty, the program says there are no Bibles to download yet.
    /// ECCLESIACAST_BIBLE_CATALOG points a test at another list (for example one
    /// served on this computer).
    /// </summary>
    public const string BibleCatalogUrl = "https://pub-ec2cd8b767e842a2970aa9564a3ea4fb.r2.dev/catalogo.json";

    public static string CurrentBibleCatalogUrl =>
        Environment.GetEnvironmentVariable("ECCLESIACAST_BIBLE_CATALOG") is { Length: > 0 } test ? test : BibleCatalogUrl;

    /// <summary>
    /// The anonymous count of use (servicios/api in the repository, on
    /// Cloudflare). ECCLESIACAST_USAGE_URL points a test at another address.
    /// </summary>
    public const string UsageCountUrl = "https://api.ecclesiacast.org/v1/uso";

    public static string CurrentUsageCountUrl =>
        Environment.GetEnvironmentVariable("ECCLESIACAST_USAGE_URL") is { Length: > 0 } test ? test : UsageCountUrl;

    /// <summary>
    /// The search of backgrounds on Pixabay, through our own service (it keeps
    /// the Pixabay key, which can not live in public code).
    /// ECCLESIACAST_BACKGROUNDS_URL points a test at another address.
    /// </summary>
    public const string BackgroundSearchUrl = "https://api.ecclesiacast.org/v1/fondos";

    public static string CurrentBackgroundSearchUrl =>
        Environment.GetEnvironmentVariable("ECCLESIACAST_BACKGROUNDS_URL") is { Length: > 0 } test ? test : BackgroundSearchUrl;

    public static bool HasDonateUrl => DonateUrl.StartsWith("https://", StringComparison.Ordinal);
}
