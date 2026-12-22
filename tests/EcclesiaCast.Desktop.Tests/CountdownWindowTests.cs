using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>Batch 28l: what the countdown window of the Mac decides, as the one of WPF does.</summary>
public sealed class CountdownWindowTests
{
    private static readonly DateTimeOffset Fixed = new(2026, 12, 20, 9, 0, 0, TimeSpan.FromHours(-3));

    private static MediaItem Media(int id, string name, MediaType type) =>
        new() { Id = id, Name = name, Type = type, Path = $"/{name}" };

    private static IReadOnlyList<(string Tab, bool TabOnTop, IReadOnlyList<(MediaItem Media, bool OnTop)> Items)> Library() =>
    [
        ("Fondos", false, [(Media(1, "olas", MediaType.Image), false), (Media(2, "nubes", MediaType.Video), false)]),
    ];

    private static (CountdownWindow Window, CountdownViewModel Vm) Open(CountdownSettings? settings = null, bool running = false)
    {
        var vm = new CountdownViewModel(settings ?? CountdownSettings.Default, running, () => Fixed, backgrounds: Library());
        var window = new CountdownWindow(vm);
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return (window, vm);
    }

    [AvaloniaFact]
    public void The_list_at_zero_has_every_action_and_the_button_only_shows_when_one_needs_media()
    {
        var (window, vm) = Open();
        var list = window.FindControl<ComboBox>("EndActionBox")!;
        var button = window.FindControl<Button>("ChooseEndButton")!;

        Assert.Equal(Enum.GetValues<CountdownEndAction>().Length, list.ItemCount);
        Assert.Equal(CountdownEndAction.Nothing, ((CountdownEndChoice)list.SelectedItem!).Action);
        Assert.False(button.IsVisible);
        Assert.Contains("Queda el mensaje de cierre", window.FindControl<TextBlock>("EndMediaText")!.Text);

        vm.EndMedia = Media(2, "nubes", MediaType.Video);
        list.SelectedItem = CountdownViewModel.EndChoices.Single(c => c.Action == CountdownEndAction.Video);
        Dispatcher.UIThread.RunJobs();

        Assert.True(button.IsVisible);
        Assert.Equal(CountdownEndAction.Video, vm.EndAction);
        Assert.Contains("«nubes»", window.FindControl<TextBlock>("EndMediaText")!.Text);
        window.Close();
    }

    [AvaloniaFact]
    public void An_action_that_needs_media_asks_for_the_list_of_the_library_by_itself()
    {
        var (window, vm) = Open();
        var asked = 0;
        vm.ChooseEndRequested += (_, _) => asked++;

        window.FindControl<ComboBox>("EndActionBox")!.SelectedItem =
            CountdownViewModel.EndChoices.Single(c => c.Action == CountdownEndAction.Announcement);
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(1, asked);
        Assert.Contains("Todavía no elegiste cuál", window.FindControl<TextBlock>("EndMediaText")!.Text);
        window.Close();
    }

    [AvaloniaFact]
    public void The_button_offers_the_library_and_a_row_chosen_goes_in_the_sentence()
    {
        var (window, vm) = Open(CountdownSettings.Default with { EndAction = CountdownEndAction.Background, EndMedia = null });
        var rows = vm.EndMenu();

        Assert.Equal("Fondos", rows[0].Header);
        rows[0].Rows![0].Click!();
        Dispatcher.UIThread.RunJobs();

        Assert.Equal("olas", vm.EndMedia!.Name);
        Assert.Contains("«olas»", window.FindControl<TextBlock>("EndMediaText")!.Text);
        window.Close();
    }

    [AvaloniaFact]
    public void The_three_places_are_radio_buttons_of_one_group()
    {
        var (window, vm) = Open();
        var both = window.FindControl<RadioButton>("PlaceBothChoice")!;
        var screen = window.FindControl<RadioButton>("PlaceScreenChoice")!;
        var stream = window.FindControl<RadioButton>("PlaceStreamChoice")!;

        Assert.True(screen.IsChecked);

        stream.IsChecked = true;
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(CountdownPlace.Stream, vm.Place);
        Assert.False(screen.IsChecked);

        both.IsChecked = true;
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(CountdownPlace.Both, vm.Place);
        Assert.False(stream.IsChecked);
        window.Close();
    }

    [AvaloniaFact]
    public void Projecting_hands_over_the_place_and_the_action_at_zero()
    {
        var (window, vm) = Open();
        window.FindControl<RadioButton>("PlaceBothChoice")!.IsChecked = true;
        vm.EndAction = CountdownEndAction.Black;
        Dispatcher.UIThread.RunJobs();

        DialogWindowTests.Press(window, "Proyectar");

        Assert.Equal(CountdownPlace.Both, vm.Choice!.Settings.Place);
        Assert.Equal(CountdownEndAction.Black, vm.Choice.Settings.EndAction);
        Assert.True(vm.Choice.Countdown!.OnScreen);
    }

    [AvaloniaFact]
    public void The_background_has_its_three_choices_and_the_stream_box_follows_the_place()
    {
        var (window, vm) = Open();
        var current = window.FindControl<RadioButton>("BackdropCurrentChoice")!;
        var logo = window.FindControl<RadioButton>("BackdropLogoChoice")!;
        var stream = window.FindControl<CheckBox>("StreamBackdropBox")!;

        Assert.True(current.IsChecked);
        Assert.False(stream.IsEnabled);
        Assert.Equal("Uno de la biblioteca", window.FindControl<RadioButton>("BackdropLibraryChoice")!.Content);
        Assert.Equal("Fondo: el que esté puesto", window.FindControl<TextBlock>("PreviewBackdropNote")!.Text);

        logo.IsChecked = true;
        window.FindControl<RadioButton>("PlaceBothChoice")!.IsChecked = true;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(CountdownBackdrop.Logo, vm.Backdrop);
        Assert.True(stream.IsEnabled);
        Assert.Equal("Fondo: el logo", window.FindControl<TextBlock>("PreviewBackdropNote")!.Text);
        window.Close();
    }

    [AvaloniaFact]
    public void The_library_choice_shows_the_name_and_the_picture_behind_the_preview()
    {
        var folder = Path.Combine(Path.GetTempPath(), "ecclesiacast-cuenta-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        try
        {
            var path = Path.Combine(folder, "fondo.png");
            using (var small = new Avalonia.Media.Imaging.RenderTargetBitmap(new Avalonia.PixelSize(16, 9)))
                small.Save(path, Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default);
            var media = new MediaItem { Id = 5, Name = "fondo", Type = MediaType.Image, Path = path };
            var (window, vm) = Open(CountdownSettings.Default);
            var picture = window.FindControl<Avalonia.Controls.Image>("PreviewBackdrop")!;
            Assert.Null(picture.Source);

            vm.BackdropMedia = media;
            vm.Backdrop = CountdownBackdrop.Library;
            for (var i = 0; i < 100 && picture.Source is null; i++)
            {
                Thread.Sleep(20);
                Dispatcher.UIThread.RunJobs();
            }

            Assert.NotNull(picture.Source);
            Assert.Equal("De la biblioteca: fondo", window.FindControl<RadioButton>("BackdropLibraryChoice")!.Content);
            Assert.Equal(string.Empty, window.FindControl<TextBlock>("PreviewBackdropNote")!.Text);

            // Back to the one on the screen: the picture goes.
            vm.Backdrop = CountdownBackdrop.Current;
            Dispatcher.UIThread.RunJobs();
            Assert.Null(picture.Source);
            window.Close();
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [AvaloniaFact]
    public void Projecting_hands_over_the_background_and_the_stream_box()
    {
        var (window, vm) = Open();
        window.FindControl<RadioButton>("BackdropLogoChoice")!.IsChecked = true;
        window.FindControl<RadioButton>("PlaceStreamChoice")!.IsChecked = true;
        Dispatcher.UIThread.RunJobs();
        window.FindControl<CheckBox>("StreamBackdropBox")!.IsChecked = true;

        DialogWindowTests.Press(window, "Proyectar");

        Assert.Equal(CountdownBackdrop.Logo, vm.Choice!.Settings.Backdrop);
        Assert.True(vm.Choice.Settings.StreamBackdrop);
    }

    [AvaloniaFact]
    public void Changing_without_restarting_is_offered_only_while_one_runs()
    {
        var (idle, _) = Open(running: false);
        Assert.False(idle.FindControl<Button>("KeepButton")!.IsVisible);
        idle.Close();

        var (running, _) = Open(running: true);
        Assert.True(running.FindControl<Button>("KeepButton")!.IsVisible);
        running.Close();
    }

    [AvaloniaFact]
    public void Changing_without_restarting_closes_the_window_with_a_choice_that_keeps_the_time()
    {
        var (window, vm) = Open(running: true);
        var closed = false;
        window.Closed += (_, _) => closed = true;
        vm.Heading = "Ya casi";
        vm.UseStyle(CountdownStyle.Presets.Single(s => s.Name == "Neón"));
        // What is in the time boxes does not matter: the time is not read.
        window.FindControl<TextBox>("MinutesBox")!.Text = "";

        DialogWindowTests.Press(window, "Cambiar sin reiniciar");

        Assert.True(closed);
        Assert.True(window.Accepted);
        Assert.True(vm.Choice!.KeepTime);
        Assert.Equal("Ya casi", vm.Choice.Countdown!.Heading);
        Assert.Equal("Neón", vm.Choice.Countdown.Style.Name);
        Assert.False(window.FindControl<TextBlock>("ErrorText")!.IsVisible);
    }

    [AvaloniaFact]
    public void A_countdown_that_goes_only_to_the_stream_is_not_on_the_screens()
    {
        var (window, vm) = Open(CountdownSettings.Default with { Place = CountdownPlace.Stream });

        Assert.True(window.FindControl<RadioButton>("PlaceStreamChoice")!.IsChecked);
        DialogWindowTests.Press(window, "Proyectar");

        Assert.False(vm.Choice!.Countdown!.OnScreen);
    }
}
