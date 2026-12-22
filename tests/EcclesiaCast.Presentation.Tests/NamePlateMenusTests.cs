using EcclesiaCast.Core.Logos;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Presentation.Tests;

/// <summary>The menu under «Elegir…» of a name plate's image: both windows build it from these rows.</summary>
public sealed class NamePlateMenusTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("ecclesiacast-placas").FullName;

    public void Dispose()
    {
        try
        {
            Directory.Delete(_folder, recursive: true);
        }
        catch (IOException)
        {
            // Choosing the video starts work on its file that may still hold
            // it: a leftover in the temporary folder does no harm.
        }
    }

    private string File(string name)
    {
        var path = Path.Combine(_folder, name);
        System.IO.File.WriteAllBytes(path, [0]);
        return path;
    }

    [Fact]
    public void Without_logos_that_can_go_on_a_plate_there_is_only_the_way_to_a_file()
    {
        using var world = new ViewModelWorld();
        // A text logo and one whose file is gone cannot go on a plate.
        world.Logos.Save(new Logo { Name = "Letras", Kind = LogoKind.Text, Text = "Iglesia" });
        world.Logos.Save(new Logo { Name = "Perdido", Kind = LogoKind.Image, Path = Path.Combine(_folder, "no.png") });
        var vm = world.Build();

        var row = Assert.Single(NamePlateMenus.Image(vm));

        Assert.Equal("Otra imagen o video de la computadora…", row.Header);
        Assert.Same(vm.ChooseNamePlateFileCommand, row.Command);
    }

    [Fact]
    public void The_logos_come_first_under_their_title_each_with_the_sign_of_what_it_is()
    {
        using var world = new ViewModelWorld();
        var picture = File("escudo_azul.png");
        var video = File("anillo.mp4");
        world.Logos.Save(new Logo { Name = "Escudo_azul", Kind = LogoKind.Image, Path = picture });
        world.Logos.Save(new Logo { Name = "Anillo", Kind = LogoKind.Video, Path = video });
        var vm = world.Build();

        var rows = NamePlateMenus.Image(vm);

        Assert.Equal(
            ["Tus logos", "🖼 Escudo_azul", "🎞 Anillo", "", "Otra imagen o video de la computadora…"],
            rows.Select(r => r.Header));
        Assert.False(rows[0].IsEnabled);
        Assert.Equal(MenuRowKind.Separator, rows[3].Kind);
        // A name somebody typed, and where the file is as its help.
        Assert.True(rows[1].IsName);
        Assert.Equal(picture, rows[1].ToolTip);

        rows[2].Click!();

        Assert.Equal(video, vm.NamePlateImagePath);
    }

    [Fact]
    public void The_menu_of_a_saved_plate_has_show_edit_and_the_two_moves_and_each_does_its_own()
    {
        using var world = new ViewModelWorld();
        var vm = world.Build();
        foreach (var name in new[] { "Ana", "Beto", "Carla" })
        {
            vm.NamePlateName = name;
            vm.SaveNamePlateCommand.Execute(null);
        }

        // The new ones go in at the top: Carla, Beto, Ana.
        var beto = vm.SavedNamePlates[1];
        var rows = NamePlateMenus.Saved(vm, beto);

        Assert.Equal(["Mostrar", "Editar", "", "Subir", "Bajar"], rows.Select(r => r.Header));
        Assert.Equal(MenuRowKind.Separator, rows[2].Kind);
        Assert.All(rows.Where(r => r.Kind == MenuRowKind.Item), r => Assert.Same(beto, r.CommandParameter));

        rows[3].Command!.Execute(beto);
        Assert.Equal(["Beto", "Carla", "Ana"], vm.SavedNamePlates.Select(p => p.Name));
        // Already at the top: it stays.
        rows[3].Command!.Execute(beto);
        Assert.Equal(["Beto", "Carla", "Ana"], vm.SavedNamePlates.Select(p => p.Name));
        rows[4].Command!.Execute(beto);
        rows[4].Command!.Execute(beto);
        rows[4].Command!.Execute(beto);
        Assert.Equal(["Carla", "Ana", "Beto"], vm.SavedNamePlates.Select(p => p.Name));

        rows[1].Command!.Execute(beto);
        Assert.Equal("Beto", vm.NamePlateName);
        Assert.True(vm.IsEditingNamePlate);

        // The order is kept in the settings.
        Assert.Equal(["Carla", "Ana", "Beto"],
            NamePlateList.Parse(world.Settings.Get(NamePlateList.SettingKey)).Select(p => p.Name));
    }
}
