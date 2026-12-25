using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Desktop.Controls;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>Editing and ordering the saved plates of the «Placas» tab (batch 28m).</summary>
public sealed partial class MainWindowTests
{
    private static ListBox PlatesList(OpenWindow open) => InTool<ListBox>(open, "PlatesBody", "SavedPlatesList");

    private static Button RowButton(OpenWindow open, NamePlate plate, string tip) =>
        PlatesList(open).ContainerFromItem(plate)!.GetVisualDescendants().OfType<Button>()
            .Single(b => ToolTip.GetTip(b) as string == tip);

    private static List<string> SavedNames(OpenWindow open) => open.Vm.SavedNamePlates.Select(p => p.Name).ToList();

    [AvaloniaFact]
    public void The_pencil_of_a_saved_plate_loads_it_above_and_Guardar_changes_it_where_it_is()
    {
        using var open = new OpenWindow();
        open.Window.Height = 1500;
        ChooseTool(open, "TabPlates");
        var before = SavedNames(open);
        var plate = open.Vm.SavedNamePlates[1];
        var label = InTool<TextBlock>(open, "PlatesBody", "EditingPlateText");
        Assert.False(label.IsVisible);

        Click(open, RowButton(open, plate, "Cargar esta placa arriba para cambiarla"));

        Assert.Equal(plate.Name, open.Vm.NamePlateName);
        Assert.Equal(plate.Role, open.Vm.NamePlateRole);
        Assert.True(label.IsVisible);
        Assert.Contains(plate.Name, label.Text);
        Assert.False(open.Vm.IsNamePlateActive);

        open.Vm.NamePlateName = "María Gómez";
        Click(open, InTool<Button>(open, "PlatesBody", "PlateSaveButton"));

        // Changed in its place, not added at the top.
        var after = SavedNames(open);
        Assert.Equal(before.Count, after.Count);
        Assert.Equal("María Gómez", after[1]);
        Assert.Equal(before[0], after[0]);
        Assert.False(label.IsVisible);
        Assert.Equal(string.Empty, open.Vm.NamePlateName);
    }

    [AvaloniaFact]
    public void Limpiar_empties_what_is_written_and_leaves_the_saved_plates_as_they_are()
    {
        using var open = new OpenWindow();
        open.Window.Height = 1500;
        ChooseTool(open, "TabPlates");
        var before = open.Vm.SavedNamePlates.ToList();
        Click(open, RowButton(open, before[0], "Cargar esta placa arriba para cambiarla"));
        open.Vm.NamePlateStreamOnly = true;

        Click(open, InTool<Button>(open, "PlatesBody", "PlateClearButton"));

        Assert.Equal(string.Empty, open.Vm.NamePlateName);
        Assert.Equal(string.Empty, open.Vm.NamePlateRole);
        Assert.False(open.Vm.NamePlateStreamOnly);
        Assert.False(open.Vm.IsEditingNamePlate);
        Assert.False(InTool<TextBlock>(open, "PlatesBody", "EditingPlateText").IsVisible);
        Assert.Equal(before, open.Vm.SavedNamePlates.ToList());
    }

    [AvaloniaFact]
    public void The_right_click_menu_of_a_plate_shows_edits_and_moves_it()
    {
        using var open = new OpenWindow();
        open.Window.Height = 1500;
        ChooseTool(open, "TabPlates");
        var tab = (PlatesTab)open.Named<UserControl>("PlatesBody");
        var plate = open.Vm.SavedNamePlates[1];
        var names = SavedNames(open);

        Click(open, PlatesList(open).ContainerFromItem(plate)!, MouseButton.Right);

        var menu = tab.OpenRowMenu!;
        Assert.Equal(["Mostrar", "Editar", "", "Subir", "Bajar"],
            menu.Items.Select(i => (i as MenuItem)?.Header as string ?? "").ToList());

        // «Subir» takes it one place up.
        ((MenuItem)menu.Items[3]!).Command!.Execute(((MenuItem)menu.Items[3]!).CommandParameter);
        Assert.Equal([names[1], names[0], .. names.Skip(2)], SavedNames(open));

        // «Editar» loads it; «Mostrar» puts it on the screen.
        ((MenuItem)menu.Items[1]!).Command!.Execute(plate);
        Assert.Equal(plate.Name, open.Vm.NamePlateName);
        ((MenuItem)menu.Items[0]!).Command!.Execute(plate);
        Assert.Equal(plate.Name, open.Vm.Projection.NamePlate?.Name);
        menu.Close();
    }

    [AvaloniaFact]
    public void A_plate_dragged_over_another_takes_its_place_and_the_order_is_kept()
    {
        using var open = new OpenWindow();
        open.Window.Height = 1500;
        ChooseTool(open, "TabPlates");
        var names = SavedNames(open);
        var list = PlatesList(open);
        Assert.True(names.Count >= 2);

        var from = Middle(open, list.ContainerFromIndex(0)!);
        var to = Middle(open, list.ContainerFromIndex(1)!);
        Drag(open, from, to);
        LetGo(open, to);

        Assert.Equal([names[1], names[0], .. names.Skip(2)], SavedNames(open));

        // The order is the church's: it is in the settings too.
        var reloaded = NamePlateList.Parse(open.Settings.Get(NamePlateList.SettingKey));
        Assert.Equal(SavedNames(open), reloaded.Select(p => p.Name).ToList());
    }
}
