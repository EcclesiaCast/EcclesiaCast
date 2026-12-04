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
