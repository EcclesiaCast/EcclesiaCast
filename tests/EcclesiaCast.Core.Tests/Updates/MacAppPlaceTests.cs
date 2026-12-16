using EcclesiaCast.Core.Updates;

namespace EcclesiaCast.Core.Tests.Updates;

/// <summary>Where the Mac program is, and whether the update can replace it there (docs/plan-mac.md, section 10).</summary>
public class MacAppPlaceTests
{
    private const string Program = "/Applications/EcclesiaCast.app/Contents/MacOS/EcclesiaCast.Desktop";

    private static Func<string, bool> Writable(params string[] folders) => folders.Contains;

    [Fact]
    public void The_bundle_is_found_from_the_program_inside_it()
    {
        Assert.Equal("/Applications/EcclesiaCast.app", MacAppPlace.BundleOf(Program));
        Assert.Null(MacAppPlace.BundleOf("/Users/ana/publish/EcclesiaCast.Desktop"));
        Assert.Null(MacAppPlace.BundleOf(null));
    }

    [Fact]
    public void In_applications_with_permission_it_can_be_replaced()
    {
        var place = MacAppPlace.Of(Program, Writable("/Applications", "/Applications/EcclesiaCast.app"));

        Assert.Equal(MacAppPlaceKind.Replaceable, place.Kind);
        Assert.Equal("/Applications/EcclesiaCast.app", place.Bundle);
    }

    [Fact]
    public void Opened_from_downloads_without_moving_it_is_read_only()
    {
        // What macOS does with a program opened where it was downloaded.
        var place = MacAppPlace.Of(
            "/private/var/folders/xy/T/AppTranslocation/1A2B/d/EcclesiaCast.app/Contents/MacOS/EcclesiaCast.Desktop",
            _ => true);

        Assert.Equal(MacAppPlaceKind.ReadOnly, place.Kind);
    }

    [Fact]
    public void Opened_from_the_dmg_it_is_read_only()
    {
        var place = MacAppPlace.Of("/Volumes/EcclesiaCast/EcclesiaCast.app/Contents/MacOS/EcclesiaCast.Desktop", _ => false);

        Assert.Equal(MacAppPlaceKind.ReadOnly, place.Kind);
    }

    [Fact]
    public void On_an_external_disk_that_can_be_written_it_can_be_replaced()
    {
        const string bundle = "/Volumes/Disco/EcclesiaCast.app";
        var place = MacAppPlace.Of(bundle + "/Contents/MacOS/EcclesiaCast.Desktop", Writable("/Volumes/Disco", bundle));

        Assert.Equal(MacAppPlaceKind.Replaceable, place.Kind);
    }

    [Fact]
    public void Without_permission_on_applications_it_says_so()
    {
        Assert.Equal(MacAppPlaceKind.NoPermission, MacAppPlace.Of(Program, _ => false).Kind);
        // Applications can be written but the program is another user's.
        Assert.Equal(MacAppPlaceKind.NoPermission, MacAppPlace.Of(Program, Writable("/Applications")).Kind);
    }

    [Fact]
    public void Outside_a_bundle_there_is_nothing_to_replace()
    {
        Assert.Equal(MacAppPlaceKind.NotABundle, MacAppPlace.Of("/Users/ana/publish/EcclesiaCast.Desktop", _ => true).Kind);
    }

    [Fact]
    public void Can_write_tries_a_real_folder()
    {
        var folder = Path.Combine(Path.GetTempPath(), $"ecclesiacast-place-{Guid.NewGuid():N}");
        Directory.CreateDirectory(folder);
        try
        {
            Assert.True(MacAppPlace.CanWrite(folder));
            Assert.Empty(Directory.GetFileSystemEntries(folder));
            Assert.False(MacAppPlace.CanWrite(Path.Combine(folder, "no-existe")));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }
}
