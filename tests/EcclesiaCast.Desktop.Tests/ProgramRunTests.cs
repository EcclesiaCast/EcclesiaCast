using Avalonia.Headless.XUnit;
using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Desktop.Services;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Services;
using Microsoft.Extensions.DependencyInjection;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>
/// The start and the end of a run, as App.xaml.cs of WPF does them (batch
/// 19b): the opening is counted, the mark of a run in progress is left and
/// read, and what opens by itself goes in WPF's order. Over a temporary
/// library; no window is shown.
/// </summary>
[Collection("Programa")]
public sealed class ProgramRunTests
{
    private const string Marker = "en-uso.marca";

    [AvaloniaFact]
    public void Starting_counts_the_opening_and_leaves_the_mark_of_a_run()
    {
        using var program = new ProgramTests.TestProgram();
        var folder = program.Services.GetRequiredService<IPlatformPaths>().DataFolder;

        var run = ProgramRun.Begin(program.Services, folder);

        Assert.Same(program.Services.GetRequiredService<FeedbackDialogs>(), run.Feedback);
        Assert.Equal(1, program.Services.GetRequiredService<FeedbackSession>().Opens);
        Assert.False(run.LastRunCrashed);
        Assert.True(File.Exists(Path.Combine(folder, Marker)));

        // The mark still there at the next start: the last run did not end on its own.
        Assert.True(ProgramRun.Begin(program.Services, folder).LastRunCrashed);
    }

    [Fact]
    public void Ending_adds_the_minutes_once_and_takes_the_mark_away()
    {
        var folder = Path.Combine(Path.GetTempPath(), "ecclesiacast-run-" + Guid.NewGuid().ToString("N"));
        try
        {
            var settings = new MemorySettings();
            var clock = new DateTime(2026, 12, 6, 10, 0, 0);
            using var services = new ServiceCollection()
                .AddSingleton(new FeedbackSession(settings, folder, "Mac", () => clock))
                .AddSingleton<FeedbackDialogs>()
                .BuildServiceProvider();

            var run = ProgramRun.Begin(services, folder);
            clock = clock.AddMinutes(90);

            run.End();
            run.End(); // the window and the system ending both say so: counted once

            Assert.Equal("90", settings.Get("usage.minutes"));
            Assert.False(File.Exists(Path.Combine(folder, Marker)));
            Assert.False(ProgramRun.Begin(services, folder).LastRunCrashed);
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Fact]
    public async Task Acerca_de_goes_first_and_only_the_first_time_then_the_package_the_tour_and_the_crash()
    {
        var settings = new MemorySettings();
        var said = new List<string>();
        var package = new TaskCompletionSource();

        Task Start() => StartupNotices.ShowAsync(
            settings,
            () => said.Add("Acerca de"),
            () =>
            {
                said.Add("Paquete de Biblias");
                return package.Task;
            },
            () => said.Add("Recorrido"),
            () => said.Add("Se cerró mal"));

        // The first time the tour waits for what the package opens.
        var first = Start();
        Assert.Equal(new[] { "Acerca de", "Paquete de Biblias" }, said);
        package.SetResult();
        await first.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        Assert.Equal(new[] { "Acerca de", "Paquete de Biblias", "Recorrido", "Se cerró mal" }, said);
        Assert.Equal("1", settings.Get(AppInfo.AboutSeenKey));

        // After that nothing waits for the package, and there is no tour.
        said.Clear();
        package = new TaskCompletionSource();
        Assert.True(Start().IsCompleted);
        Assert.Equal(new[] { "Paquete de Biblias", "Se cerró mal" }, said);
    }

    [Fact]
    public void A_tour_that_cannot_start_does_not_stand_in_the_way()
    {
        var said = new List<string>();

        var start = StartupNotices.ShowAsync(
            new MemorySettings(), () => { }, () => Task.CompletedTask,
            () => throw new InvalidOperationException("sin recorrido"),
            () => said.Add("Se cerró mal"));

        Assert.True(start.IsCompletedSuccessfully);
        Assert.Equal(new[] { "Se cerró mal" }, said);
    }

    private sealed class MemorySettings : ISettingsStore
    {
        private readonly Dictionary<string, string> _values = new();

        public string? Get(string key) => _values.GetValueOrDefault(key);

        public void Set(string key, string value) => _values[key] = value;
    }
}
