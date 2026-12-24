using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Avalonia.Media.Imaging;
using Avalonia.VisualTree;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.ViewModels;
using Xunit;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>The small picture of a background, on the button over the slides and in the countdown's menus.</summary>
public sealed class BackgroundThumbnailTests
{
    [AvaloniaFact]
    public void The_button_of_the_Bibles_background_shows_its_picture_when_there_is_one()
    {
        using var open = new MainWindowTests.OpenWindow();
        var thumb = open.Window.GetLogicalDescendants().OfType<Border>().Single(b => b.Name == "BibleBackgroundThumb");
        Assert.False(thumb.IsVisible);

        var picture = new RenderTargetBitmap(new PixelSize(16, 9));
        open.Vm.BibleBackgroundPicture = picture;
        ScreenBenchTests.Settle();

        Assert.True(thumb.IsVisible);
        Assert.Same(picture, ((Image)thumb.Child!).Source);
    }

    [AvaloniaFact]
    public void The_countdowns_menu_puts_a_picture_before_each_name()
    {
        var media = new MediaItem { Name = "Olas_azules", Type = MediaType.Image, Path = "no-existe.png" };
        IReadOnlyList<MenuRow> rows =
        [
            new(MenuRowKind.Item, "Fondos", IsName: true,
                Rows: [new(MenuRowKind.Item, media.Name, IsName: true, Media: media)]),
        ];
        var menu = MainWindow.MenuOf(rows);

        CountdownWindow.AddPictures(menu, rows);

        var entry = menu.Items.OfType<MenuItem>().Single().Items.OfType<MenuItem>().Single();
        var header = Assert.IsType<StackPanel>(entry.Header);
        Assert.IsType<Image>(Assert.IsType<Border>(header.Children[0]).Child);
        // The name as it is: a text block takes no «_» for itself.
        Assert.Equal("Olas_azules", Assert.IsType<TextBlock>(header.Children[1]).Text);
    }
}
