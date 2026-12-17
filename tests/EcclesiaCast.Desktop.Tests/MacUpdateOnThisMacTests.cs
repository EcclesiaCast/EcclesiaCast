using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using EcclesiaCast.Core.Updates;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>
/// The update of the Mac for real (batch 25), on GitHub's Mac: two small
/// programs «EcclesiaCast.app» of different versions are built here (a few
/// lines of C, signed ad hoc like the real one), the new one is packed with
/// ditto as bundle.sh packs it, and the program's own <see cref="MacUpdateInstaller"/>
/// opens it, checks it and starts the helper, which swaps one for the other
/// and opens the new one. Nothing comes from the internet: the .zip is served
/// from memory. Runs only where asked (<c>ECCLESIACAST_PROBAR_ACTUALIZACION=1</c>,
/// the desktop-mac.yml run).
/// </summary>
[System.Runtime.Versioning.SupportedOSPlatform("macos")]
public sealed class MacUpdateOnThisMacTests : IDisposable
{
    private const string AskedFor = "ECCLESIACAST_PROBAR_ACTUALIZACION";

    // With spaces, as the real ones: the data folder is in «Application
    // Support», and the helper gets every path as an argument.
    private readonly string _root = Path.Combine(Path.GetTempPath(), "ecclesiacast actualización " + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        try { Directory.Delete(_root, recursive: true); } catch (IOException) { /* es un temporal */ }
    }

    private string Applications => Path.Combine(_root, "Mis Aplicaciones");

    private string Target => Path.Combine(Applications, "EcclesiaCast.app");

    /// <summary>Where each copy of the test program writes its version when it opens.</summary>
    private string Mark => Path.Combine(_root, "abrio.txt");

    private string HelperLog => Path.Combine(_root, "logs", "actualizacion-mac.log");

    private static void OnlyWhereAsked()
    {
        Assert.SkipUnless(Environment.GetEnvironmentVariable(AskedFor) == "1",
            $"Arma programas y abre uno: sólo con {AskedFor}=1 (la Mac de GitHub).");
        Assert.SkipUnless(OperatingSystem.IsMacOS(), "Es la prueba de la Mac.");
    }

    [Fact]
    public async Task The_helper_swaps_the_old_app_for_the_new_one_and_the_new_one_opens()
    {
        OnlyWhereAsked();
        await MakeAppAsync(Target, "1.0.0");
        var installer = Installer(out var offer, await PackNewAsync("2.0.0"), "2.0.0");

        // The steps of «Actualizar ahora», with the real ditto and codesign.
        var staged = await installer.PrepareAsync(offer, null, TestContext.Current.CancellationToken);
        Assert.Equal("2.0.0", MacUpdateInstaller.BundleVersion(staged));
        Assert.Empty(Directory.GetFiles(Path.Combine(_root, "actualizacion"), "*.zip"));

        // A process that ends in two seconds plays the program that closes.
        using var program = Process.Start("/bin/sleep", "2")!;
        installer.HandOver(staged, Target, offer.Version, program.Id, reopen: true);

        await WaitForAsync(() => File.Exists(Mark) && File.ReadAllText(Mark).Contains("2.0.0"),
            "la versión nueva no se abrió");
        Console.WriteLine(File.ReadAllText(HelperLog));

        Assert.Equal("2.0.0", MacUpdateInstaller.BundleVersion(Target));
        Assert.Equal(["2.0.0"], File.ReadAllLines(Mark));
        Assert.Equal(0, (await RunAsync("/usr/bin/codesign", "--verify", "--deep", "--strict", Target)).ExitCode);
        Assert.Equal(new[] { "EcclesiaCast.app" }, Entries(Applications));
        Assert.Contains("Listo", File.ReadAllText(HelperLog));
        Assert.Contains("backup 2.0.0", _log);
    }

    [Fact]
    public async Task A_new_app_with_a_broken_signature_leaves_the_old_one_in_place_and_opens_it()
    {
        OnlyWhereAsked();
        await MakeAppAsync(Target, "1.0.0");
        var installer = Installer(out var offer, await PackNewAsync("2.0.0"), "2.0.0");
        var staged = await installer.PrepareAsync(offer, null, TestContext.Current.CancellationToken);

        // Damaged after the check, on its way to the helper: the signature
        // seals Info.plist, so a changed one no longer passes codesign.
        var plist = Path.Combine(staged, "Contents", "Info.plist");
        File.WriteAllText(plist, File.ReadAllText(plist).Replace(
            "<string>EcclesiaCast</string>", "<string>EcclesiaCast roto</string>", StringComparison.Ordinal));

        using var program = Process.Start("/bin/sleep", "1")!;
        installer.HandOver(staged, Target, offer.Version, program.Id, reopen: true);

        await WaitForAsync(() => File.Exists(Mark) && File.ReadAllText(Mark).Contains("1.0.0"),
            "la versión anterior no se volvió a abrir");
        Console.WriteLine(File.ReadAllText(HelperLog));

        Assert.Equal("1.0.0", MacUpdateInstaller.BundleVersion(Target));
        Assert.Equal(new[] { "EcclesiaCast.app" }, Entries(Applications));
        Assert.Contains("No se cambió el programa", File.ReadAllText(HelperLog));
    }

    // ── Armar los programas de prueba ────────────────────────────

    private readonly List<string> _log = [];

    private MacUpdateInstaller Installer(out UpdateOffer offer, byte[] zip, string version)
    {
        var asset = new ReleaseAsset(
            $"EcclesiaCast-{version}-mac-chip-apple.zip", "https://example.invalid/mac.zip", zip.Length,
            Convert.ToHexString(SHA256.HashData(zip)).ToLowerInvariant());
        offer = new UpdateOffer(AppVersion.TryParse(version)!, "v" + version, false, "", asset);

        var client = new HttpClient(new FromMemory(zip));
        return new MacUpdateInstaller(
            new UpdateDownloader(client),
            new ProcessCommandRunner(),
            v => _log.Add($"backup {v}"),
            Path.Combine(_root, "actualizacion"),
            HelperLog);
    }

    /// <summary>The new version, packed as bundle.sh packs the real one: ditto -c -k --keepParent.</summary>
    private async Task<byte[]> PackNewAsync(string version)
    {
        var app = Path.Combine(_root, "fuente", "EcclesiaCast.app");
        await MakeAppAsync(app, version);
        var zip = Path.Combine(_root, "fuente", "nueva.zip");
        await MustAsync("/usr/bin/ditto", "-c", "-k", "--keepParent", app, zip);
        return await File.ReadAllBytesAsync(zip);
    }

    /// <summary>
    /// An «EcclesiaCast.app» of <paramref name="version"/> whose program only
    /// writes its version in <see cref="Mark"/> and ends; in the background,
    /// with no window and no icon in the Dock.
    /// </summary>
    private async Task MakeAppAsync(string app, string version)
    {
        var macOS = Path.Combine(app, "Contents", "MacOS");
        Directory.CreateDirectory(macOS);

        var source = Path.Combine(_root, $"prueba-{version}.c");
        await File.WriteAllTextAsync(source, $$"""
            #include <stdio.h>
            int main(void) {
                FILE *f = fopen("{{Mark}}", "a");
                if (!f) return 1;
                fprintf(f, "{{version}}\n");
                fclose(f);
                return 0;
            }
            """);
        await MustAsync("/usr/bin/cc", "-O2", "-o", Path.Combine(macOS, "Prueba"), source);

        await File.WriteAllTextAsync(Path.Combine(app, "Contents", "Info.plist"), $"""
            <?xml version="1.0" encoding="UTF-8"?>
            <!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
            <plist version="1.0">
            <dict>
              <key>CFBundleExecutable</key>
              <string>Prueba</string>
              <key>CFBundleIdentifier</key>
              <string>org.ecclesiacast.prueba-actualizacion</string>
              <key>CFBundleName</key>
              <string>EcclesiaCast</string>
              <key>CFBundlePackageType</key>
              <string>APPL</string>
              <key>CFBundleShortVersionString</key>
              <string>{version}</string>
              <key>CFBundleVersion</key>
              <string>{version}</string>
              <key>LSBackgroundOnly</key>
              <true/>
            </dict>
            </plist>
            """);

        await MustAsync("/usr/bin/codesign", "--force", "--deep", "--sign", "-", app);
    }

    /// <summary>What is in a folder, hidden leftovers («.EcclesiaCast-anterior.app») included.</summary>
    private static string[] Entries(string folder) =>
        Directory.GetFileSystemEntries(folder).Select(entry => Path.GetFileName(entry)).ToArray();

    private static async Task WaitForAsync(Func<bool> done, string failure)
    {
        for (var i = 0; i < 300; i++)
        {
            if (done())
                return;
            await Task.Delay(200);
        }

        Assert.Fail(failure + " en un minuto");
    }

    private static async Task MustAsync(string program, params string[] arguments)
    {
        var result = await RunAsync(program, arguments);
        Assert.True(result.ExitCode == 0, $"{program} terminó con {result.ExitCode}: {result.Output}");
    }

    private static Task<CommandResult> RunAsync(string program, params string[] arguments) =>
        new ProcessCommandRunner().RunAsync(program, arguments, CancellationToken.None);

    private sealed class FromMemory(byte[] body) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(body) });
    }
}
