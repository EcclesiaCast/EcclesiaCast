using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>
/// What goes into EcclesiaCast.app besides the program (src/EcclesiaCast.Desktop/mac,
/// batch 24). The .app itself is made only on a Mac (bundle.sh, in GitHub);
/// these check, on any system, the pieces it takes from the repository.
/// </summary>
public sealed class MacBundleTests
{
    private static readonly string Mac = Path.Combine(RepoRoot(), "src", "EcclesiaCast.Desktop", "mac");

    [Fact]
    public void InfoPlist_NamesTheIconThatIsThere_AndTheBundleIdentifier()
    {
        var plist = XDocument.Load(Path.Combine(Mac, "Info.plist"));
        var keys = plist.Root!.Element("dict")!.Elements().ToList();
        string Value(string key) => (string)keys[keys.FindIndex(e => e.Name == "key" && (string)e == key) + 1];

        // macOS ties permissions and preferences to it: it never changes (plan, section 8).
        Assert.Equal("org.ecclesiacast.app", Value("CFBundleIdentifier"));
        Assert.Equal("15.0", Value("LSMinimumSystemVersion"));
        var icon = Value("CFBundleIconFile");
        Assert.True(File.Exists(Path.Combine(Mac, icon)), $"Info.plist nombra {icon}, que no está en mac/");
    }

    [Fact]
    public void Icns_HasEverySizeAMacAsksFor_AsPictures()
    {
        var bytes = File.ReadAllBytes(Path.Combine(Mac, "EcclesiaCast.icns"));
        Assert.Equal("icns", Encoding.ASCII.GetString(bytes, 0, 4));
        Assert.Equal(bytes.Length, BigEndian(bytes, 4));

        var found = new Dictionary<string, int>();
        for (var at = 8; at < bytes.Length;)
        {
            var type = Encoding.ASCII.GetString(bytes, at, 4);
            var length = BigEndian(bytes, at + 4);
            Assert.True(length > 8 && at + length <= bytes.Length, $"La entrada {type} está cortada");
            // Each entry is a PNG; its width is in the IHDR, 16 bytes in.
            Assert.Equal(0x89, bytes[at + 8]);
            Assert.Equal("PNG", Encoding.ASCII.GetString(bytes, at + 9, 3));
            found[type] = BigEndian(bytes, at + 8 + 16);
            at += length;
        }

        var expected = new Dictionary<string, int>
        {
            ["icp4"] = 16, ["icp5"] = 32, ["icp6"] = 64, ["ic07"] = 128, ["ic08"] = 256,
            ["ic09"] = 512, ["ic10"] = 1024, ["ic11"] = 32, ["ic12"] = 64, ["ic13"] = 256, ["ic14"] = 512,
        };
        Assert.Equal(expected.OrderBy(e => e.Key), found.OrderBy(e => e.Key));
    }

    [Fact]
    public void LibVlcNotice_NamesThePackageTheProgramUses()
    {
        var csproj = File.ReadAllText(Path.Combine(RepoRoot(), "src", "EcclesiaCast.Desktop", "EcclesiaCast.Desktop.csproj"));
        var version = Regex.Match(csproj, "\"VideoLAN\\.LibVLC\\.Mac\" Version=\"([^\"]+)\"").Groups[1].Value;
        Assert.NotEmpty(version);

        // When the package moves to a new LibVLC, the notice inside the .app
        // has to say so (and which VLC it carries): LGPL, plan section 14.
        var notice = File.ReadAllText(Path.Combine(Mac, "licencias", "LibVLC.md"));
        Assert.Contains($"`VideoLAN.LibVLC.Mac` {version}", notice);
        Assert.Contains("GNU LESSER GENERAL PUBLIC LICENSE", File.ReadAllText(Path.Combine(Mac, "licencias", "LGPL-2.1.txt")));
        Assert.Contains("GNU GENERAL PUBLIC LICENSE", File.ReadAllText(Path.Combine(Mac, "licencias", "GPL-2.0.txt")));
    }

    [Fact]
    public void BundleScript_CopiesWhatItNeeds_AndNamesTheFilesAsTheReleaseDoes()
    {
        var script = File.ReadAllText(Path.Combine(Mac, "bundle.sh"));
        Assert.Contains("EcclesiaCast.icns", script);
        Assert.Contains("licencias/LibVLC.md", script);
        Assert.Contains("NAME=\"EcclesiaCast-${VERSION}-mac-chip-apple\"", script);
    }

    private static int BigEndian(byte[] b, int at) => (b[at] << 24) | (b[at + 1] << 16) | (b[at + 2] << 8) | b[at + 3];

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "EcclesiaCast.slnx")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("No encontré la raíz del repositorio");
    }
}
