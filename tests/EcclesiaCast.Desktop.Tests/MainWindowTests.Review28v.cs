using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Desktop.Services;
using EcclesiaCast.ScreenSamples;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>What batch 28v left without a test of its own.</summary>
public sealed partial class MainWindowTests
{
    [AvaloniaFact]
    public void On_the_Mac_a_second_cmd_borrar_is_not_taken_for_the_first_one_held()
    {
        using var open = new OpenWindow(mac: true);

        void PressDown()
        {
            open.Window.KeyPressQwerty(PhysicalKey.MetaLeft, RawInputModifiers.Meta);
            open.Window.KeyPressQwerty(PhysicalKey.Backspace, RawInputModifiers.Meta);
        }

        PressDown();
        Assert.False(open.Window.IsKeyRepeating);
        open.Window.KeyPressQwerty(PhysicalKey.Backspace, RawInputModifiers.Meta);
        Assert.True(open.Window.IsKeyRepeating);

        // macOS may keep for itself the ⌫ going up while ⌘ is held: ⌘ going up is enough.
        open.Window.KeyReleaseQwerty(PhysicalKey.MetaLeft, RawInputModifiers.None);
        PressDown();
        Assert.False(open.Window.IsKeyRepeating);
    }

    [AvaloniaFact]
    public void An_empty_carrusel_explains_how_it_starts_and_another_empty_tab_how_to_add()
    {
        using var open = WithMediaBar();
        MainWindowSamples.OpenEmptyMediaTab(open.Vm);
        ScreenBenchTests.Settle();
        var plain = InBar<StackPanel>(open, "MediaEmptyText");
        var carousel = InBar<TextBlock>(open, "MediaEmptyCarousel");
        Assert.True(plain.IsEffectivelyVisible);
        Assert.False(carousel.IsVisible);

        open.Vm.SlideshowMediaTabs = new HashSet<string>([open.Vm.SelectedMediaTab!], StringComparer.OrdinalIgnoreCase);
        MainWindowSamples.OpenMediaBar(open.Vm);
        MainWindowSamples.OpenEmptyMediaTab(open.Vm);
        ScreenBenchTests.Settle();

        Assert.False(plain.IsVisible);
        Assert.True(carousel.IsEffectivelyVisible);
        Assert.Equal(open.Vm.MediaEmptyHint, carousel.Text);
    }

    [AvaloniaFact]
    public void The_button_of_the_songs_background_shows_its_picture()
    {
        using var open = new OpenWindow();
        var thumb = open.Window.GetLogicalDescendants().OfType<Border>().Single(b => b.Name == "SongBackgroundThumb");
        Assert.False(thumb.IsVisible);

        var picture = new RenderTargetBitmap(new PixelSize(16, 9));
        open.Vm.SongBackgroundPicture = picture;
        ScreenBenchTests.Settle();

        Assert.True(thumb.IsVisible);
        Assert.Same(picture, ((Image)thumb.Child!).Source);
    }

    [AvaloniaFact]
    public async Task A_picture_read_ahead_is_there_when_it_is_projected()
    {
        var path = Path.Combine(Path.GetTempPath(), $"ecclesiacast-antes-{Guid.NewGuid():N}.png");
        try
        {
            using (var picture = new RenderTargetBitmap(new PixelSize(32, 18)))
                picture.Save(path, PngBitmapEncoderOptions.Default);
            var media = new MediaItem { Name = "Foto", Type = MediaType.Image, Path = path };
            var width = Pictures.DecodeWidthFor(media);
            Assert.Null(Pictures.Cached(path, width));

            await Pictures.PrefetchAsync(media);
            // Held on purpose: the cache alone lets go of what nobody draws.
            GC.Collect();
            GC.WaitForPendingFinalizers();

            Assert.NotNull(Pictures.Cached(path, width));
            // A video or a file that is gone is nothing to read, and no error.
            await Pictures.PrefetchAsync(new MediaItem { Name = "Video", Type = MediaType.Video, Path = path });
            await Pictures.PrefetchAsync(new MediaItem { Name = "Falta", Type = MediaType.Image, Path = path + "x" });
        }
        finally
        {
            File.Delete(path);
        }
    }
}
