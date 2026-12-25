using System.Security.Cryptography;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.Threading;
using EcclesiaCast.Core.Tests.Updates;
using EcclesiaCast.Core.Updates;
using EcclesiaCast.Data.Persistence;
using EcclesiaCast.Desktop.Services;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.Strings;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>
/// The update with an installer (Windows). Everything is local: a server on
/// this computer gives the list and the file, and the launcher only writes
/// down what it was asked to run. No installer is ever downloaded or started.
/// </summary>
public sealed class InstallerUpdatesTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("ecclesiacast-update-").FullName;
    private readonly byte[] _installer = [.. Enumerable.Range(0, 4096).Select(i => (byte)i)];

    private static CancellationToken Cancel => TestContext.Current.CancellationToken;

    private readonly List<InstallerUpdates> _made = [];

    public void Dispose()
    {
        // The program keeps the installer until it ends; here the folder has to go.
        _made.ForEach(updates => updates.Release());
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        // Windows or the antivirus may still hold the program one of them has just run:
        // a temporary folder left behind is not worth failing a test.
        try { Directory.Delete(_folder, recursive: true); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    private sealed class FakeLauncher : IInstallerLauncher
    {
        public List<(string Path, string Arguments)> Launched { get; } = [];

        public Exception? Fails { get; set; }

        public void Launch(string installerPath, string arguments)
        {
            if (Fails is not null)
                throw Fails;
            Launched.Add((installerPath, arguments));
        }
    }

    private sealed class Signatures(SignatureInfo installed, SignatureInfo candidate) : ISignatureReader
    {
        public SignatureInfo Read(string path) => path.EndsWith("-setup.exe", StringComparison.Ordinal) ? candidate : installed;
    }

    private (InstallerUpdates Updates, FakeLauncher Launcher, List<string> Closed) Make(ISignatureReader? signatures = null)
    {
        var dbPath = Path.Combine(_folder, "ecclesiacast.db");
        using (var db = new AppDbContext(dbPath))
            db.Database.EnsureCreated();

        var launcher = new FakeLauncher();
        var closed = new List<string>();
        var updates = new InstallerUpdates(
            new MemorySettings(), () => false, new FeedbackSession(new MemorySettings(), _folder), launcher,
            signatures ?? new Signatures(SignatureInfo.Unsigned, SignatureInfo.Unsigned), _folder, dbPath)
        {
            Work = Path.Combine(_folder, "bajada"),
            Close = () => closed.Add("closed"),
        };
        _made.Add(updates);
        return (updates, launcher, closed);
    }

    private UpdateOffer Offer(string url, byte[]? announced = null) => new(
        AppVersion.TryParse("9.0.0")!, "v9.0.0", false, "• Algo.",
        new ReleaseAsset("EcclesiaCast-9.0.0-setup.exe", url, _installer.Length,
            Convert.ToHexString(SHA256.HashData(announced ?? _installer)).ToLowerInvariant()),
        "• Algo.");

    [Fact]
    public async Task It_offers_the_installer_of_windows_and_not_the_one_of_the_mac()
    {
        var list = """
            [{"tag_name":"v9.0.0","body":"- Algo","assets":[
              {"name":"EcclesiaCast-9.0.0-mac-chip-apple.zip","browser_download_url":"https://example.com/m.zip","size":1},
              {"name":"EcclesiaCast-9.0.0-setup.exe","browser_download_url":"https://example.com/s.exe","size":2}]}]
            """;
        using var server = new LocalHttpServer(_ => ServerResponse.Ok(list));
        var (made, _, _) = Make();
        var updates = new InstallerUpdates(new MemorySettings(), () => false, new FeedbackSession(new MemorySettings(), _folder),
            new FakeLauncher(), new Signatures(SignatureInfo.Unsigned, SignatureInfo.Unsigned), _folder, "x.db")
        {
            FeedUrl = server.BaseUrl,
        };

        var offer = await updates.SearchAsync(AppVersion.TryParse("1.0.0")!, skipped: null);

        Assert.Equal("EcclesiaCast-9.0.0-setup.exe", offer!.Installer.Name);
    }

    [Fact]
    public async Task A_good_file_is_downloaded_the_library_copied_and_the_installer_run_before_closing()
    {
        using var server = new LocalHttpServer(_ => ServerResponse.Ok(_installer));
        var (updates, launcher, closed) = Make();

        var path = await updates.PrepareAsync(Offer(server.BaseUrl + "/s.exe"), new Progress<UpdateProgress>(), Cancel);

        Assert.Equal(_installer, await File.ReadAllBytesAsync(path, Cancel));
        Assert.True(File.Exists(Path.Combine(_folder, "respaldos", "antes-de-9.0.0.db")));
        Assert.Empty(launcher.Launched);
        Assert.Empty(closed);

        updates.InstallAndClose(path);

        Assert.Equal([(path, UpdateInstaller.InstallerArguments)], launcher.Launched);
        Assert.Equal(["closed"], closed);
    }

    [Fact]
    public async Task A_file_that_is_not_the_announced_one_is_thrown_away_and_nothing_runs()
    {
        using var server = new LocalHttpServer(_ => ServerResponse.Ok(_installer));
        var (updates, launcher, _) = Make();

        var failed = await Assert.ThrowsAsync<UpdateException>(() => updates.PrepareAsync(
            Offer(server.BaseUrl + "/s.exe", announced: [1, 2, 3]), new Progress<UpdateProgress>(), Cancel));

        Assert.Equal(UpdateFailure.Invalid, failed.Failure);
        Assert.False(File.Exists(Path.Combine(_folder, "bajada", "EcclesiaCast-9.0.0-setup.exe")));
        Assert.Empty(launcher.Launched);
    }

    [Fact]
    public async Task An_unsigned_installer_is_refused_when_the_installed_program_is_signed()
    {
        using var server = new LocalHttpServer(_ => ServerResponse.Ok(_installer));
        var (updates, launcher, _) = Make(new Signatures(new SignatureInfo("CN=EcclesiaCast", true), SignatureInfo.Unsigned));

        var failed = await Assert.ThrowsAsync<UpdateException>(() => updates.PrepareAsync(
            Offer(server.BaseUrl + "/s.exe"), new Progress<UpdateProgress>(), Cancel));

        Assert.Equal(UpdateFailure.Invalid, failed.Failure);
        Assert.Empty(launcher.Launched);
    }

    /// <summary>Swaps the file the moment its signature is read: right after the first check of its SHA-256.</summary>
    private sealed class SwappingSignatures : ISignatureReader
    {
        public SignatureInfo Read(string path)
        {
            if (path.EndsWith("-setup.exe", StringComparison.Ordinal))
            {
                try { File.WriteAllBytes(path, new byte[4096]); } catch (IOException) { }
            }

            return SignatureInfo.Unsigned;
        }
    }

    [Fact]
    public async Task An_installer_changed_after_its_first_check_is_not_run()
    {
        using var server = new LocalHttpServer(_ => ServerResponse.Ok(_installer));
        var (updates, launcher, _) = Make(new SwappingSignatures());

        var failed = await Assert.ThrowsAsync<UpdateException>(() => updates.PrepareAsync(
            Offer(server.BaseUrl + "/s.exe"), new Progress<UpdateProgress>(), Cancel));

        Assert.Equal(UpdateFailure.Invalid, failed.Failure);
        Assert.Empty(launcher.Launched);
        Assert.False(File.Exists(Path.Combine(_folder, "bajada", "EcclesiaCast-9.0.0-setup.exe")));
    }

    [Fact]
    public async Task Once_checked_nobody_can_change_the_installer_and_it_still_runs()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "La edición con instalador es la de Windows.");

        // A small program of Windows itself stands for the installer: it prints a line and ends, without a window.
        var program = await File.ReadAllBytesAsync(Path.Combine(Environment.SystemDirectory, "whoami.exe"), Cancel);
        using var server = new LocalHttpServer(_ => ServerResponse.Ok(program));
        var (updates, _, _) = Make();
        var offer = Offer(server.BaseUrl + "/s.exe") with
        {
            Installer = new ReleaseAsset("EcclesiaCast-9.0.0-setup.exe", server.BaseUrl + "/s.exe", program.Length,
                Convert.ToHexString(SHA256.HashData(program)).ToLowerInvariant()),
        };

        var path = await updates.PrepareAsync(offer, new Progress<UpdateProgress>(), Cancel);

        Assert.ThrowsAny<IOException>(() => File.WriteAllBytes(path, [1]));
        Assert.ThrowsAny<IOException>(() => File.Delete(path));
        Assert.ThrowsAny<IOException>(() => File.Move(path, path + ".otro"));
        Assert.ThrowsAny<IOException>(() => Directory.Move(Path.GetDirectoryName(path)!, Path.Combine(_folder, "otra")));

        using var running = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(path)
        {
            UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true,
        })!;
        await running.StandardOutput.ReadToEndAsync(Cancel);
        await running.WaitForExitAsync(Cancel);
        Assert.Equal(0, running.ExitCode);
    }

    /// <summary>What made the test above fail now and then: an antivirus still looking at the program just written.</summary>
    [Fact]
    public async Task A_file_the_antivirus_holds_for_a_moment_is_waited_for()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "En otros sistemas un archivo abierto se puede reemplazar.");

        var held = Path.Combine(_folder, "bajada", "EcclesiaCast-9.0.0-setup.exe");
        using var server = new LocalHttpServer(request =>
        {
            var antivirus = new FileStream(held, FileMode.Create, FileAccess.Write, FileShare.None);
            Task.Delay(500).ContinueWith(done => antivirus.Dispose());
            return ServerResponse.Ok(_installer);
        });
        var (updates, _, _) = Make();

        var path = await updates.PrepareAsync(Offer(server.BaseUrl + "/s.exe"), new Progress<UpdateProgress>(), Cancel);

        Assert.Equal(_installer, await File.ReadAllBytesAsync(path, Cancel));
    }

    [Fact]
    public async Task Trying_again_downloads_over_the_installer_that_was_held()
    {
        using var server = new LocalHttpServer(_ => ServerResponse.Ok(_installer));
        var (updates, _, _) = Make();
        var offer = Offer(server.BaseUrl + "/s.exe");

        var path = await updates.PrepareAsync(offer, new Progress<UpdateProgress>(), Cancel);

        Assert.Equal(path, await updates.PrepareAsync(offer, new Progress<UpdateProgress>(), Cancel));
    }

    [Fact]
    public async Task What_runs_is_the_file_that_was_checked_even_when_its_folder_was_a_link()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Los enlaces de carpeta son de Windows.");

        var real = Directory.CreateDirectory(Path.Combine(_folder, "real"));
        var link = Path.Combine(_folder, "bajada");
        using (var make = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(
                   "cmd.exe", $"/c mklink /J \"{link}\" \"{real.FullName}\"") { CreateNoWindow = true, UseShellExecute = false })!)
            await make.WaitForExitAsync(Cancel);
        using var server = new LocalHttpServer(_ => ServerResponse.Ok(_installer));
        var (updates, _, _) = Make();

        var path = await updates.PrepareAsync(Offer(server.BaseUrl + "/s.exe"), new Progress<UpdateProgress>(), Cancel);

        // The link can go anywhere now: it is not what runs.
        Directory.Delete(link);
        Assert.Equal("real", Path.GetFileName(Path.GetDirectoryName(path)));
        Assert.Equal(_installer, await File.ReadAllBytesAsync(path, Cancel));
    }

    [Fact]
    public async Task A_permission_refused_lets_go_of_the_installer_and_keeps_the_program_open()
    {
        using var server = new LocalHttpServer(_ => ServerResponse.Ok(_installer));
        var (updates, launcher, closed) = Make();
        launcher.Fails = new UpdateException(UpdateFailure.Launch, "x");
        var path = await updates.PrepareAsync(Offer(server.BaseUrl + "/s.exe"), new Progress<UpdateProgress>(), Cancel);

        Assert.Throws<UpdateException>(() => updates.InstallAndClose(path));

        Assert.Empty(closed);
        File.Delete(path);
    }

    // ── La ventana ───────────────────────────────────────────────

    private sealed class FakeSteps : IInstallerUpdateSteps
    {
        public bool IsProjecting { get; set; }

        public Exception? PrepareFails { get; set; }

        public List<string> Done { get; } = [];

        public Task<string> PrepareAsync(UpdateOffer offer, IProgress<UpdateProgress> progress, CancellationToken cancellation)
        {
            Done.Add("prepare");
            return PrepareFails is null ? Task.FromResult("setup.exe") : Task.FromException<string>(PrepareFails);
        }

        public void InstallAndClose(string installerPath) => Done.Add("install " + installerPath);
    }

    private UpdateWindow Open(FakeSteps steps)
    {
        var window = new UpdateWindow(Offer("https://example.com/s.exe"), "1.5.0", steps);
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return window;
    }

    private static void Update(Window window)
    {
        window.FindControl<Button>("MainButton")!.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaFact]
    public void Update_now_downloads_and_runs_the_installer()
    {
        var steps = new FakeSteps();
        var window = Open(steps);

        Update(window);

        Assert.Equal(["prepare", "install setup.exe"], steps.Done);
        Assert.Equal(Textos.Actualizar_Instalando, window.FindControl<TextBlock>("StatusText")!.Text);
        window.Close();
    }

    [AvaloniaFact]
    public void While_projecting_it_asks_first_and_no_leaves_everything_as_it_was()
    {
        using var notices = new AnsweringNotices(yes: false);
        var steps = new FakeSteps { IsProjecting = true };
        var window = Open(steps);

        Update(window);

        Assert.Empty(steps.Done);
        window.Close();
    }

    [AvaloniaFact]
    public void A_refused_permission_is_said_in_words()
    {
        var steps = new FakeSteps
        {
            PrepareFails = new UpdateException(UpdateFailure.Launch, "x", new System.ComponentModel.Win32Exception(1223)),
        };
        var window = Open(steps);

        Update(window);

        Assert.Equal(Textos.Actualizar_Error_Permiso, window.FindControl<TextBlock>("ErrorText")!.Text);
        window.Close();
    }
}
