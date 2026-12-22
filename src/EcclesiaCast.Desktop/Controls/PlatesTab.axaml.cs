using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Controls;

/// <summary>
/// The tab «Placas» of the text tools. What each thing does is
/// MainViewModel's; the menu under «Elegir…» is
/// <see cref="NamePlateMenus.Image"/>.
/// </summary>
public sealed partial class PlatesTab : UserControl
{
    public PlatesTab()
    {
        InitializeComponent();
        // On the way down: the list takes the press to choose the row.
        SavedPlatesList.AddHandler(PointerPressedEvent, OnListPressed, RoutingStrategies.Tunnel, handledEventsToo: true);
        SavedPlatesList.AddHandler(ContextRequestedEvent, OnListContext, RoutingStrategies.Tunnel);

        // Dragged to a new place in the list (WPF: SavedPlatesList_PreviewMouseMove and _Drop).
        _ = new RowDrag(SavedPlatesList, row => row is NamePlate plate
            ? (PlaylistDrag.Carrying(PlateRow, plate), DragDropEffects.Move)
            : null);
        DragDrop.AddDragOverHandler(SavedPlatesList, OnDragOver);
        DragDrop.AddDropHandler(SavedPlatesList, OnDrop);
    }

    /// <summary>A saved plate carried inside the program from one place of the list to another.</summary>
    private static readonly DataFormat<NamePlate> PlateRow =
        DataFormat.CreateInProcessFormat<NamePlate>("EcclesiaCast.NamePlateRow");

    /// <summary>The menu of a saved plate that is open, for the tests.</summary>
    internal ContextMenu? OpenRowMenu { get; private set; }

    /// <summary>Right click on a saved plate: show, edit, up, down.</summary>
    private void OnListContext(object? sender, ContextRequestedEventArgs e)
    {
        if (DataContext is not MainViewModel vm
            || e.Source is not Visual source
            || source.FindAncestorOfType<ListBoxItem>(includeSelf: true) is not { DataContext: NamePlate plate } row)
            return;

        OpenRowMenu?.Close();
        OpenRowMenu = MainWindow.MenuOf(NamePlateMenus.Saved(vm, plate));
        OpenRowMenu.Placement = PlacementMode.Pointer;
        OpenRowMenu.PlacementTarget = row;
        OpenRowMenu.Open(row);
        e.Handled = true;
    }

    private static void OnDragOver(object? sender, DragEventArgs e)
    {
        e.DragEffects = e.DataTransfer.Contains(PlateRow) ? DragDropEffects.Move : DragDropEffects.None;
        e.Handled = true;
    }

    /// <summary>Dropped on a plate it takes its place; below the last one it goes to the end.</summary>
    private void OnDrop(object? sender, DragEventArgs e)
    {
        e.Handled = true;
        if (DataContext is not MainViewModel vm || e.DataTransfer.TryGetValue(PlateRow) is not { } plate)
            return;

        var target = (e.Source as Visual)?.FindAncestorOfType<ListBoxItem>(includeSelf: true);
        var index = target?.DataContext is NamePlate over
            ? vm.SavedNamePlates.IndexOf(over)
            : vm.SavedNamePlates.Count - 1;
        vm.MoveSavedNamePlate(plate, index);
    }

    /// <summary>The menu of «Elegir…» that is open, for the tests.</summary>
    internal ContextMenu? OpenMenu { get; private set; }

    private void ChooseImage_Click(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainViewModel vm || sender is not Control anchor)
            return;

        OpenMenu?.Close();
        OpenMenu = MainWindow.MenuOf(NamePlateMenus.Image(vm));
        OpenMenu.PlacementTarget = anchor;
        OpenMenu.Open(anchor);
    }

    /// <summary>The second press of a double click on a saved plate puts it on the screen.</summary>
    private void OnListPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.ClickCount != 2 || DataContext is not MainViewModel vm
            || !e.GetCurrentPoint(SavedPlatesList).Properties.IsLeftButtonPressed
            || e.Source is not Visual source
            // On 🗑 the second press belongs to the button.
            || source.FindAncestorOfType<Button>(includeSelf: true) is not null
            || source.FindAncestorOfType<ListBoxItem>(includeSelf: true)?.DataContext is not NamePlate plate)
            return;

        vm.ShowSavedNamePlateCommand.Execute(plate);
        e.Handled = true;
    }
}
