using EcclesiaCast.Core.Media;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Presentation.Tests;

/// <summary>
/// Batch 28l, «Cambiar sin reiniciar»: what the window hands over and what the
/// program does with it while a countdown runs.
/// </summary>
public sealed class CountdownKeepTimeTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 20, 9, 0, 0, TimeSpan.FromHours(-3));

    private static CountdownStyle Preset(string name) => CountdownStyle.Presets.Single(s => s.Name == name);

    /// <summary>Answers what the test says and writes down what it was asked.</summary>
    private sealed class ScriptedDialog : ICountdownDialog
    {
        public CountdownChoice? Next { get; set; }

        public bool? AskedWhileRunning { get; private set; }

        public CountdownChoice? Show(
            CountdownSettings settings, bool isRunning,
            IReadOnlyList<(string Tab, bool TabOnTop, IReadOnlyList<(MediaItem Media, bool OnTop)> Items)> backgrounds)
        {
            AskedWhileRunning = isRunning;
            return Next;
        }
    }

    [Fact]
    public void Keeping_hands_over_the_words_the_style_and_the_place_and_no_time()
    {
        var window = new CountdownViewModel(CountdownSettings.Default with { Place = CountdownPlace.Both }, isRunning: true, () => Now);
        window.Heading = "  Ya casi ";
        window.FinishedMessage = "Pasen";
        window.UseStyle(Preset("Moderno"));
        window.PlaceStream = true;
        // The time is whatever is written: not read, so a bad one does not stop it.
        window.Minutes = "xx";

        window.Keep();

        var choice = window.Choice!;
        Assert.True(choice.KeepTime);
        Assert.False(choice.Stop);
        Assert.False(window.HasError);
        Assert.Equal("Ya casi", choice.Countdown!.Heading);
        Assert.Equal("Pasen", choice.Countdown.FinishedMessage);
        Assert.Equal("Moderno", choice.Countdown.Style.Name);
        Assert.False(choice.Countdown.OnScreen);
        Assert.Equal("Moderno", choice.Settings.Style.Name);
        Assert.Equal(CountdownPlace.Stream, choice.Settings.Place);
        Assert.Equal(5, choice.Settings.Minutes);
    }

    [Fact]
    public void Keeping_hands_over_what_happens_at_zero_too()
    {
        var window = new CountdownViewModel(CountdownSettings.Default, isRunning: true, () => Now);
        window.EndAction = CountdownEndAction.Black;

        window.Keep();

        Assert.Equal(CountdownEndAction.Black, window.Choice!.Settings.EndAction);
    }

    [Fact]
    public void The_one_that_runs_takes_the_new_words_and_style_and_keeps_its_time()
    {
        using var world = new ViewModelWorld();
        var dialog = new ScriptedDialog();
        var vm = world.Build(countdownDialog: dialog);
        var now = DateTimeOffset.Now;

        // A first countdown, ten minutes.
        var first = Countdown.ForMinutes(10, now, "Empezamos en", "¡Bienvenidos!");
        dialog.Next = new CountdownChoice(first, CountdownSettings.Default, Stop: false);
        vm.OpenCountdownCommand.Execute(null);
        Assert.False(dialog.AskedWhileRunning);
        Assert.Equal(first.EndsAt, vm.Projection.Countdown!.EndsAt);

        // Changed without restarting: only the words, the style and the place travel.
        var style = Preset("Elegante");
        var changed = new Countdown(now.AddMinutes(3), "Ya casi", "Pasen") { Style = style };
        dialog.Next = new CountdownChoice(changed, CountdownSettings.Default with { Style = style }, Stop: false, KeepTime: true);
        vm.OpenCountdownCommand.Execute(null);

        Assert.True(dialog.AskedWhileRunning);
        var running = vm.Projection.Countdown!;
        Assert.Equal(first.EndsAt, running.EndsAt);
        Assert.Equal("Ya casi", running.Heading);
        Assert.Equal("Pasen", running.FinishedMessage);
        Assert.Equal("Elegante", running.Style.Name);
        Assert.True(running.OnScreen);
    }

    [Fact]
    public void Keeping_a_paused_one_leaves_it_paused()
    {
        using var world = new ViewModelWorld();
        var dialog = new ScriptedDialog();
        var vm = world.Build(countdownDialog: dialog);
        var now = DateTimeOffset.Now;

        dialog.Next = new CountdownChoice(Countdown.ForMinutes(10, now, "Empezamos en", ""), CountdownSettings.Default, Stop: false);
        vm.OpenCountdownCommand.Execute(null);
        vm.ToggleCountdownPauseCommand.Execute(null);
        var paused = vm.Projection.Countdown!;
        Assert.True(paused.IsPaused);

        dialog.Next = new CountdownChoice(
            new Countdown(now, "Ya casi", "") with { Style = Preset("Grande") }, CountdownSettings.Default, Stop: false, KeepTime: true);
        vm.OpenCountdownCommand.Execute(null);

        var after = vm.Projection.Countdown!;
        Assert.True(after.IsPaused);
        Assert.Equal(paused.PausedLeft, after.PausedLeft);
        Assert.Equal("Ya casi", after.Heading);
        Assert.Equal("Grande", after.Style.Name);
    }
}
