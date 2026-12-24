using Avalonia.Headless.XUnit;
using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Core.Logos;
using EcclesiaCast.Core.Performance;
using EcclesiaCast.Core.Updates;
using EcclesiaCast.Desktop.Platform;
using EcclesiaCast.Desktop.Services;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>What the Avalonia program does at startup since batch 28u, as WPF's App does.</summary>
[Collection("Programa")]
public sealed class StartupOnWindowsTests
{
    private static string LogoFile => Path.Combine(PlatformServices.Paths.DataFolder, "logos", DefaultLogo.FileName);

    [AvaloniaFact]
    public void The_logo_of_the_program_comes_in_once_with_a_picture_that_opens()
    {
        using var program = new ProgramTests.TestProgram();
        var logos = program.Services.GetRequiredService<ILogoRepository>();

        var vm = program.Services.GetRequiredService<MainViewModel>();

        var added = Assert.Single(logos.GetAll(), l => l.Path == LogoFile);
        using (var picture = new Avalonia.Media.Imaging.Bitmap(LogoFile))
            Assert.True(picture.PixelSize.Width > 100);

        // The next start finds it there, and once deleted it stays deleted.
        vm.ReloadAfterRelink();
        Assert.Single(logos.GetAll(), l => l.Path == LogoFile);
        logos.Delete(added.Id);
        vm.ReloadAfterRelink();
        Assert.DoesNotContain(logos.GetAll(), l => l.Path == LogoFile);
    }

    [AvaloniaFact]
    public void A_picture_already_in_its_place_is_not_written_over()
    {
        using var program = new ProgramTests.TestProgram(data: folder =>
        {
            Directory.CreateDirectory(Path.Combine(folder, "logos"));
            File.WriteAllText(Path.Combine(folder, "logos", DefaultLogo.FileName), "la de la iglesia");
        });

        program.Services.GetRequiredService<MainViewModel>();

        Assert.Equal("la de la iglesia", File.ReadAllText(LogoFile));
        Assert.DoesNotContain(program.Services.GetRequiredService<ILogoRepository>().GetAll(), l => l.Path == LogoFile);
    }

    [AvaloniaFact]
    public void The_answers_given_to_the_installer_reach_the_program()
    {
        var choices = new Choices();
        using var program = new ProgramTests.TestProgram(new SystemParts { InstallerChoices = choices });

        program.Services.GetRequiredService<MainViewModel>();

        Assert.Contains(LowPerformance.InstallerValueName, choices.Asked);
    }

    [AvaloniaFact]
    public void Updates_are_offered_only_where_something_can_start_the_installer()
    {
        Assert.SkipWhen(OperatingSystem.IsMacOS(), "En la Mac se actualiza de otra manera.");

        var parts = new SystemParts { Installer = new NoLauncher() };
        using (var program = new ProgramTests.TestProgram(parts))
        {
            Assert.IsType<InstallerUpdates>(program.Services.GetRequiredService<IUpdates>());
            Assert.NotNull(program.Services.GetService<ProgramUpdates>());
            Assert.True(new AvaloniaPlatformInfo(parts).IsAvailable(Feature.Updates));
        }

        // The test edition brings no launcher: nothing searches and nothing is offered.
        using (var program = new ProgramTests.TestProgram())
        {
            Assert.Null(program.Services.GetService<ProgramUpdates>());
            Assert.IsNotType<InstallerUpdates>(program.Services.GetRequiredService<IUpdates>());
            Assert.False(new AvaloniaPlatformInfo().IsAvailable(Feature.Updates));
        }
    }

    [Fact]
    public async Task The_watchdog_asks_the_window_and_stops_when_told()
    {
        var asked = new SemaphoreSlim(0);
        var watchdog = new UiWatchdog(answer => { answer(); asked.Release(); });

        watchdog.Start();
        Assert.True(await asked.WaitAsync(TimeSpan.FromSeconds(20), TestContext.Current.CancellationToken));
        watchdog.Stop();

        // At most the one under way; after it, silence for more than two turns.
        await asked.WaitAsync(TimeSpan.FromMilliseconds(700), TestContext.Current.CancellationToken);
        Assert.False(await asked.WaitAsync(TimeSpan.FromMilliseconds(1200), TestContext.Current.CancellationToken));
    }

    [Fact]
    public void A_folder_whose_disk_cannot_be_read_does_not_stop_the_start()
    {
        // A network folder has no drive to ask.
        Assert.Equal(DiskSpaceWarning.Check(null), DiskSpaceWarning.Check(@"\\servidor-que-no-existe\compartida"));
    }

    private sealed class Choices : IInstallerSettings
    {
        public List<string> Asked { get; } = [];

        public string? ReadChoice(string valueName)
        {
            Asked.Add(valueName);
            return null;
        }
    }

    private sealed class NoLauncher : IInstallerLauncher
    {
        public void Launch(string installerPath, string arguments) => throw new InvalidOperationException();
    }
}
