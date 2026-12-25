using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Core.Themes;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Presentation.Tests;

/// <summary>The announcement with a QR code from inside the sermon designer (tanda 28y).</summary>
public sealed class SongDesignerQrTests
{
    private static SongDesignerViewModel Designer() => new(
        new Song
        {
            Title = "La gracia",
            IsSermon = true,
            Sections = [SermonSlides.Create(SermonFormat.Title, "#FFFFFF", "La gracia")],
        },
        new SlideTheme { Name = "Principal", TextColor = "#FFFFFF", FontFamily = "Segoe UI" },
        new FixedColorPicker("#123456"), new NoFonts(),
        // Not asked here.
        new SermonLook { Choices = _ => [], ChooseLook = _ => null, EditTheme = _ => null! });

    private static int BoxWithTheCode(SongDesignerViewModel vm, int slide)
    {
        for (var box = 0; box < 10; box++)
        {
            vm.SelectedBox = box;
            if (vm.QrContent(slide) is not null)
                return box;
        }

        return -1;
    }

    [Fact]
    public void The_announcement_goes_after_the_chosen_slide_and_its_link_can_be_changed()
    {
        var vm = Designer();
        var at = vm.InsertQrAnnouncement(0, new QrAnnouncementAnswer("Ofrendas", "Gracias", "https://uno.example"));
        Assert.Equal(1, at);
        Assert.Null(vm.QrContent(0));

        Assert.True(BoxWithTheCode(vm, at) >= 0);
        Assert.Equal("https://uno.example", vm.QrContent(at));

        vm.ChangeQr(at, "https://dos.example");
        Assert.Equal("https://dos.example", vm.QrContent(at));
    }

    [Fact]
    public void A_box_that_is_not_a_code_is_left_as_it_is()
    {
        var vm = Designer();
        var at = vm.InsertQrAnnouncement(0, new QrAnnouncementAnswer("Ofrendas", "", "https://uno.example"));
        var code = BoxWithTheCode(vm, at);

        vm.SelectedBox = code == 0 ? 1 : 0;
        Assert.Null(vm.QrContent(at));
        vm.ChangeQr(at, "https://dos.example");

        vm.SelectedBox = code;
        Assert.Equal("https://uno.example", vm.QrContent(at));
    }

    [Fact]
    public void The_code_is_called_by_its_name_in_the_list_and_over_its_outline()
    {
        var vm = Designer();
        var at = vm.InsertQrAnnouncement(0, new QrAnnouncementAnswer("Ofrendas", "Gracias", "https://uno.example"));
        var code = BoxWithTheCode(vm, at);

        Assert.Equal("Código QR", vm.BoxNames(at)[code + 1]);
        Assert.Single(vm.BoxNames(at), "Código QR");
        Assert.True(vm.Panel(vm.OverrideOf(at)!, at).IsQr);
        vm.SelectedBox = -1;
        Assert.Single(vm.Ghosts(at), g => g.Label == "Código QR");
        Assert.False(vm.Panel(vm.OverrideOf(at)!, at).IsQr);
    }
}
