using System.Security.Cryptography;
using EcclesiaCast.Core.Updates;

namespace EcclesiaCast.Core.Tests.Updates;

/// <summary>
/// The update of the Mac, as far as Windows can follow it: the commands of
/// the Mac (ditto, codesign, the helper) are a fake that writes down what it
/// was asked. The real swap is tried on GitHub's Mac (MacUpdateOnThisMacTests).
/// </summary>
public class MacUpdateInstallerTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), $"ecclesiacast-mac-update-test-{Guid.NewGuid():N}");
    private readonly List<IDisposable> _disposables = [];
    private readonly List<string> _log = [];

    public void Dispose()
    {
        foreach (var item in _disposables)
            item.Dispose();
        try { Directory.Delete(_folder, recursive: true); } catch (IOException) { }
    }

    /// <summary>
    /// «ditto -x -k» leaves an EcclesiaCast.app with <paramref name="version"/>
    /// in its Info.plist; codesign says what it is told.
    /// </summary>
    private sealed class FakeCommands(
        List<string> log, string version = "1.0.1", bool signed = true, int dittoExit = 0, int apps = 1, Action? whileSigning = null)
        : ICommandRunner
    {
        public Task<CommandResult> RunAsync(string program, IReadOnlyList<string> arguments, CancellationToken cancellation)
        {
            log.Add($"{Path.GetFileName(program)} {string.Join(' ', arguments.Select(Path.GetFileName))}");
            if (program.EndsWith("ditto", StringComparison.Ordinal))
            {
                for (var i = 0; i < apps && dittoExit == 0; i++)
                {
                    var contents = Path.Combine(arguments[^1], i == 0 ? "EcclesiaCast.app" : $"Otro{i}.app", "Contents");
                    Directory.CreateDirectory(contents);
                    File.WriteAllText(Path.Combine(contents, "Info.plist"), Plist(version));
                }

                return Task.FromResult(new CommandResult(dittoExit, dittoExit == 0 ? "" : "ditto: roto"));
            }

            whileSigning?.Invoke();
            return Task.FromResult(new CommandResult(signed ? 0 : 1, signed ? "" : "invalid signature"));
        }

        public void StartDetached(string program, IReadOnlyList<string> arguments) =>
            log.Add($"start {program} {string.Join(' ', arguments)}");
    }

    private static string Plist(string version) => $"""
        <?xml version="1.0" encoding="UTF-8"?>
        <!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
        <plist version="1.0">
        <dict>
          <key>CFBundleName</key>
          <string>EcclesiaCast</string>
          <key>CFBundleShortVersionString</key>
          <string>{version}</string>
        </dict>
        </plist>
        """;

    private static readonly byte[] Content = MakeContent();

    private static byte[] MakeContent()
    {
        var bytes = new byte[50_000];
        new Random(7).NextBytes(bytes);
        return bytes;
    }

    private static string Sha(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

    private UpdateOffer Offer(string version = "1.0.1", string? sha = "right")
    {
        var server = new LocalHttpServer(_ => ServerResponse.Ok(Content));
        _disposables.Add(server);
        var asset = new ReleaseAsset(
            $"EcclesiaCast-{version}-mac-chip-apple.zip", server.BaseUrl + "/mac.zip", Content.Length,
            sha == "right" ? Sha(Content) : sha);
        return new UpdateOffer(AppVersion.TryParse(version)!, "v" + version, false, "", asset);
    }

    private MacUpdateInstaller Build(FakeCommands? commands = null, Action<AppVersion>? backup = null)
    {
        var client = new HttpClient();
        _disposables.Add(client);
        return new MacUpdateInstaller(
            new UpdateDownloader(client),
            commands ?? new FakeCommands(_log),
            backup ?? (version => _log.Add($"backup {version}")),
            Path.Combine(_folder, "actualizacion"),
            Path.Combine(_folder, "logs", "actualizacion-mac.log"));
    }

    [Fact]
    public async Task A_cancel_that_arrives_as_codesign_ends_leaves_no_version_ready()
    {
        using var cancel = new CancellationTokenSource();
        var installer = Build(new FakeCommands(_log, whileSigning: cancel.Cancel));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => installer.PrepareAsync(Offer(), null, cancel.Token));

        // Nothing waits to go in when the program closes.
        Assert.False(Directory.Exists(installer.UnpackFolder));
        Assert.Empty(Directory.GetFiles(Path.Combine(_folder, "actualizacion"), "*.zip"));
    }

    [Fact]
    public async Task Prepare_downloads_checks_the_hash_unpacks_with_ditto_and_checks_the_signature()
    {
        var installer = Build();
        var steps = new List<UpdateStep>();

        var app = await installer.PrepareAsync(Offer(), new SyncProgress(p =>
        {
            if (steps.Count == 0 || steps[^1] != p.Step)
                steps.Add(p.Step);
        }), CancellationToken.None);

        Assert.Equal([UpdateStep.Downloading, UpdateStep.Verifying, UpdateStep.Unpacking], steps);
        Assert.Equal(Path.Combine(installer.UnpackFolder, "EcclesiaCast.app"), app);
        Assert.Equal(
            ["ditto -x -k EcclesiaCast-1.0.1-mac-chip-apple.zip nueva", "codesign --verify --deep --strict EcclesiaCast.app"],
            _log);
        // The .zip is not kept once opened, and the library is copied only when the program closes.
        Assert.Empty(Directory.GetFiles(Path.Combine(_folder, "actualizacion"), "*.zip"));
    }

    [Fact]
    public async Task A_zip_without_the_hash_from_github_is_not_used()
    {
        var installer = Build();

        var ex = await Assert.ThrowsAsync<UpdateException>(() =>
            installer.PrepareAsync(Offer(sha: null), null, CancellationToken.None));

        Assert.Equal(UpdateFailure.Invalid, ex.Failure);
        Assert.Empty(_log);
    }

    [Fact]
    public async Task A_zip_whose_hash_does_not_match_is_deleted_and_never_opened()
    {
        var installer = Build();

        var ex = await Assert.ThrowsAsync<UpdateException>(() =>
            installer.PrepareAsync(Offer(sha: new string('0', 64)), null, CancellationToken.None));

        Assert.Equal(UpdateFailure.Invalid, ex.Failure);
        Assert.Empty(_log);
        Assert.Empty(Directory.GetFiles(Path.Combine(_folder, "actualizacion")));
    }

    [Fact]
    public async Task A_zip_that_ditto_can_not_open_says_so()
    {
        var installer = Build(new FakeCommands(_log, dittoExit: 1));

        var ex = await Assert.ThrowsAsync<UpdateException>(() => installer.PrepareAsync(Offer(), null, CancellationToken.None));

        Assert.Equal(UpdateFailure.Unpack, ex.Failure);
        Assert.False(Directory.Exists(installer.UnpackFolder));
    }

    [Fact]
    public async Task An_app_with_a_broken_signature_is_thrown_away()
    {
        var installer = Build(new FakeCommands(_log, signed: false));

        var ex = await Assert.ThrowsAsync<UpdateException>(() => installer.PrepareAsync(Offer(), null, CancellationToken.None));

        Assert.Equal(UpdateFailure.Invalid, ex.Failure);
        Assert.False(Directory.Exists(installer.UnpackFolder));
    }

    [Fact]
    public async Task An_app_of_another_version_than_announced_is_thrown_away()
    {
        var installer = Build(new FakeCommands(_log, version: "1.0.0"));

        var ex = await Assert.ThrowsAsync<UpdateException>(() => installer.PrepareAsync(Offer(), null, CancellationToken.None));

        Assert.Equal(UpdateFailure.Invalid, ex.Failure);
        Assert.Contains("1.0.0", ex.InnerException!.Message);
    }

    [Fact]
    public async Task A_beta_matches_the_plain_number_bundle_sh_writes()
    {
        var installer = Build(new FakeCommands(_log, version: "1.5.0"));

        var app = await installer.PrepareAsync(Offer(version: "1.5.0-beta.2"), null, CancellationToken.None);

        Assert.EndsWith("EcclesiaCast.app", app);
    }

    [Fact]
    public async Task A_zip_with_two_programs_inside_is_not_used()
    {
        var installer = Build(new FakeCommands(_log, apps: 2));

        var ex = await Assert.ThrowsAsync<UpdateException>(() => installer.PrepareAsync(Offer(), null, CancellationToken.None));

        Assert.Equal(UpdateFailure.Invalid, ex.Failure);
    }

    [Fact]
    public async Task Handing_over_copies_the_library_then_starts_the_helper_with_its_arguments()
    {
        var installer = Build();
        var app = await installer.PrepareAsync(Offer(), null, CancellationToken.None);
        _log.Clear();

        installer.HandOver(app, "/Applications/EcclesiaCast.app", AppVersion.TryParse("1.0.1")!, 4321, reopen: true);

        var script = Path.Combine(_folder, "actualizacion", MacUpdateInstaller.HelperName);
        var log = Path.Combine(_folder, "logs", "actualizacion-mac.log");
        Assert.Equal(
            ["backup 1.0.1", $"start /bin/sh {script} 4321 {app} /Applications/EcclesiaCast.app 1 {log}"],
            _log);
        Assert.Equal(MacUpdateInstaller.HelperScript(), File.ReadAllText(script));
    }

    [Fact]
    public async Task Without_a_copy_of_the_library_the_helper_is_not_started()
    {
        var installer = Build(backup: _ => throw new IOException("disco lleno"));
        var app = await installer.PrepareAsync(Offer(), null, CancellationToken.None);
        _log.Clear();

        var ex = Assert.Throws<UpdateException>(() =>
            installer.HandOver(app, "/Applications/EcclesiaCast.app", AppVersion.TryParse("1.0.1")!, 1, reopen: false));

        Assert.Equal(UpdateFailure.Backup, ex.Failure);
        Assert.Empty(_log);
    }

    [Fact]
    public void Closing_later_does_not_reopen_the_program()
    {
        Assert.Equal("0", MacUpdateInstaller.HelperArguments("s", 1, "n", "t", reopen: false, "l")[4]);
        Assert.Equal("1", MacUpdateInstaller.HelperArguments("s", 1, "n", "t", reopen: true, "l")[4]);
    }

    [Fact]
    public void The_helper_is_inside_the_program_with_unix_line_ends()
    {
        var script = MacUpdateInstaller.HelperScript();

        Assert.StartsWith("#!/bin/sh\n", script);
        Assert.DoesNotContain("\r", script);
    }

    [Fact]
    public void The_helper_copies_the_new_app_whole_before_it_moves_the_old_one()
    {
        var script = MacUpdateInstaller.HelperScript();
        int At(string text)
        {
            var index = script.IndexOf(text, StringComparison.Ordinal);
            Assert.True(index >= 0, $"Falta «{text}» en el ayudante");
            return index;
        }

        var waits = At("while kill -0 \"$PID\"");
        var copies = At("ditto \"$NEW\" \"$INCOMING\"");
        var checks = At("codesign --verify --deep --strict \"$INCOMING\"");
        // As plain text: «EcclesiaCast (1).app» is not a pattern.
        Assert.DoesNotContain("pgrep", script);
        Assert.Contains("case \"$line\" in \"$TARGET\"/Contents/MacOS/*)", script);
        var notReopened = At("if in_use; then");
        var setsAside = At("mv \"$TARGET\" \"$PREVIOUS\"");
        var putsInPlace = At("mv \"$INCOMING\" \"$TARGET\"");
        var deletesOld = script.LastIndexOf("rm -rf \"$PREVIOUS\"", StringComparison.Ordinal);

        Assert.True(waits < copies && copies < checks && checks < notReopened && notReopened < setsAside
                    && setsAside < putsInPlace && putsInPlace < deletesOld);
    }

    [Fact]
    public void Plain_version_drops_the_suffix()
    {
        Assert.Equal("1.4.0", MacUpdateInstaller.PlainVersion(AppVersion.TryParse("1.4.0-mac.12")!));
        Assert.Equal("1.4.0", MacUpdateInstaller.PlainVersion(AppVersion.TryParse("v1.4.0")!));
    }

    [Fact]
    public void The_version_of_a_bundle_without_info_plist_is_null()
    {
        Assert.Null(MacUpdateInstaller.BundleVersion(Path.Combine(_folder, "Nada.app")));
    }

    private sealed class SyncProgress(Action<UpdateProgress> report) : IProgress<UpdateProgress>
    {
        public void Report(UpdateProgress value) => report(value);
    }
}
