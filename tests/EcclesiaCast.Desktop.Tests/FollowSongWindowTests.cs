using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.Threading;
using EcclesiaCast.Core.Diagnostics;
using EcclesiaCast.Core.Listening;
using EcclesiaCast.Desktop.Platform;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>
/// «Seguir la canción» where the system can listen, with a pretend input, model
/// and listener: no microphone is opened and nothing is downloaded.
/// </summary>
[Collection("Programa")]
public sealed class FollowSongWindowTests
{
    private static void TurnOn(string dataFolder) =>
        File.WriteAllText(Path.Combine(dataFolder, HiddenFeatures.FollowTheSong + ".txt"), string.Empty);

    private static T Named<T>(Control root, string name) where T : Control => root.FindControl<T>(name)!;

    [AvaloniaFact]
    public void Without_something_that_listens_it_is_not_offered_even_with_the_file()
    {
        using var program = new ProgramTests.TestProgram(data: TurnOn);

        Assert.False(program.Services.GetRequiredService<MainViewModel>().HasFollowSong);
    }

    [AvaloniaFact]
    public void The_window_picks_the_input_and_the_way_and_turns_listening_on()
    {
        var ear = new FakeEar();
        var listener = new FakeListener();
        var parts = new SystemParts { Listening = new SongListening(new FakeInputs(), ear, _ => listener) };
        Assert.True(new AvaloniaPlatformInfo(parts).IsAvailable(Feature.FollowSong));
        using var program = new ProgramTests.TestProgram(parts, TurnOn);
        var main = program.Services.GetRequiredService<MainViewModel>();
        Assert.True(main.HasFollowSong);
        var window = new ListeningWindow(main);
        window.Show();

        // No model yet: it is asked for, and pressing to listen says so.
        Assert.True(Named<Border>(window, "ModelBox").IsVisible);
        Assert.Equal("Micrófono", main.SelectedListenDevice?.Name);
        main.ToggleListeningCommand.Execute(null);
        Assert.Null(listener.Device);

        Named<Button>(window, "DownloadButton").Command!.Execute(null);
        Dispatcher.UIThread.RunJobs();
        Assert.False(Named<Border>(window, "ModelBox").IsVisible);

        Named<RadioButton>(window, "AnticipateRadio").IsChecked = true;
        Assert.Equal(MainViewModel.ListenAnticipate, main.ListenModeIndex);
        main.ListenModeIndex = MainViewModel.ListenFollow;
        Assert.True(Named<RadioButton>(window, "FollowRadio").IsChecked);

        Named<Button>(window, "ToggleButton").Command!.Execute(null);
        Assert.True(main.IsListening);
        Assert.Equal("Micrófono", listener.Device?.Name);

        window.Close();
        Assert.True(main.IsListening);
        main.ShutDownListening();
        Assert.True(listener.Disposed);
    }

    private sealed class FakeInputs : ISoundInput
    {
        public IReadOnlyList<SoundInputDevice> Devices() => [new("", "Micrófono", Loopback: false)];
    }

    private sealed class FakeEar : ISpeechEar
    {
        public string ModelSizeText => "unos 550 MB";

        public bool HasModel { get; private set; }

        public Task DownloadModelAsync(IProgress<double>? progress, CancellationToken cancel)
        {
            HasModel = true;
            return Task.CompletedTask;
        }
    }

    private sealed class FakeListener : ISongListener
    {
        public event Action<HeardWindow>? Heard;

        public event Action<string>? Failed;

        public event Action<bool>? Ready;

        public SoundInputDevice? Device { get; private set; }

        public bool Disposed { get; private set; }

        public float TakeLevel() => 0;

        public void Start(SoundInputDevice device) => Device = device;

        public void Stop()
        {
        }

        public void Dispose() => Disposed = true;

        public void Say(string text) => Heard?.Invoke(new HeardWindow(text, 6, 1, 0.5f));

        public void Break(string why) => Failed?.Invoke(why);

        public void Loaded() => Ready?.Invoke(true);
    }
}
