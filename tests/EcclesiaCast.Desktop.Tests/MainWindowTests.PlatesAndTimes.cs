using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Desktop.Controls;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>Placas de nombre and Tiempos (batch 21c), with real keys and presses.</summary>
public sealed partial class MainWindowTests
{
    [AvaloniaFact]
    public void Enter_in_the_name_or_the_role_of_a_plate_shows_it()
    {
        using var open = new OpenWindow();
        ChooseTool(open, "TabPlates");
        var show = InTool<Button>(open, "PlatesBody", "PlateShowButton");
        open.Vm.NamePlateName = string.Empty;

        Focused(InTool<TextBox>(open, "PlatesBody", "PlateNameBox"));
        Type(open, "Ana Ruiz");
        Press(open, PhysicalKey.Enter);

        Assert.True(open.Vm.IsNamePlateActive);
        Assert.Contains("lit", show.Classes);

        Click(open, InTool<Button>(open, "PlatesBody", "PlateHideButton"));
        Assert.False(open.Vm.IsNamePlateActive);
        Assert.DoesNotContain("lit", show.Classes);

        open.Vm.NamePlateName = "Luis";
        Focused(InTool<TextBox>(open, "PlatesBody", "PlateRoleBox"));
        Type(open, "Anuncios");
        Press(open, PhysicalKey.Enter);

        Assert.True(open.Vm.IsNamePlateActive);
        Assert.Equal("Anuncios", open.Vm.NamePlateRole);
    }

    [AvaloniaFact]
    public void A_plate_shown_from_the_tab_is_on_the_LIVE_and_leaves_with_Quitar()
    {
        // Batch 23: the Mac's LIVE (and output) never got the plate.
        using var open = new OpenWindow();
        ChooseTool(open, "TabPlates");
        var live = open.Named<ProjectedView>("LiveView").SlideView;
        open.Vm.NamePlateName = "Ana Ruiz";

        Click(open, InTool<Button>(open, "PlatesBody", "PlateShowButton"));
        Assert.Equal("Ana Ruiz", live.NamePlate?.Name);

        Click(open, InTool<Button>(open, "PlatesBody", "PlateHideButton"));
        Assert.Null(live.NamePlate);
    }

    [AvaloniaFact]
    public void The_style_and_the_time_of_a_plate_are_the_ones_chosen_in_the_boxes()
    {
        using var open = new OpenWindow();
        ChooseTool(open, "TabPlates");
        var style = InTool<ComboBox>(open, "PlatesBody", "PlateStyleBox");
        var time = InTool<ComboBox>(open, "PlatesBody", "PlateTimeBox");

        Assert.Equal(open.Vm.NamePlateStyleName, style.SelectedItem);
        Assert.Equal(open.Vm.NamePlateAutoHide, time.SelectedIndex);

        var other = open.Vm.NamePlateStyleNames.First(n => n != open.Vm.NamePlateStyleName);
        style.SelectedItem = other;
        time.SelectedIndex = 3;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(other, open.Vm.NamePlateStyleName);
        Assert.Equal(3, open.Vm.NamePlateAutoHide);
    }

    private static Point RowOf(OpenWindow open, NamePlate plate)
    {
        var list = InTool<ListBox>(open, "PlatesBody", "SavedPlatesList");
        var row = list.ContainerFromItem(plate)!;
        return row.TranslatePoint(new Point(20, row.Bounds.Height / 2), open.Window)!.Value;
    }

    [AvaloniaFact]
    public void A_saved_plate_goes_on_screen_with_a_double_click_and_goes_away_with_its_bin()
    {
        using var open = new OpenWindow();
        // Tall enough for the list under the form.
        open.Window.Height = 1500;
        ChooseTool(open, "TabPlates");
        var plate = open.Vm.SavedNamePlates[1];
        Assert.False(InTool<TextBlock>(open, "PlatesBody", "NoPlatesText").IsVisible);

        var written = open.Vm.NamePlateName;
        var at = RowOf(open, plate);
        TestMouse.Click(open.Window, at);
        Dispatcher.UIThread.RunJobs();
        // One click only chooses it (1.6.1: the fields are filled with ✏ Editar, not by choosing).
        Assert.False(open.Vm.IsNamePlateActive);
        Assert.Equal(written, open.Vm.NamePlateName);

        // The second press of a double click, at the instant of the first.
        TestMouse.ClickAgain(open.Window, at);
        Dispatcher.UIThread.RunJobs();

        Assert.True(open.Vm.IsNamePlateActive);
        Assert.Equal(plate.Name, open.Vm.Projection.NamePlate!.Name);

        var list = InTool<ListBox>(open, "PlatesBody", "SavedPlatesList");
        foreach (var saved in open.Vm.SavedNamePlates.ToList())
        {
            var bin = list.ContainerFromItem(saved)!.GetVisualDescendants().OfType<Button>()
                .Single(b => ToolTip.GetTip(b) as string == "Borrar esta placa de la lista");
            Click(open, bin);
        }

        Assert.Empty(open.Vm.SavedNamePlates);
        Assert.True(InTool<TextBlock>(open, "PlatesBody", "NoPlatesText").IsVisible);
    }

    [AvaloniaFact]
    public void Elegir_opens_the_rows_of_the_common_menu_under_the_button()
    {
        using var open = new OpenWindow();
        ChooseTool(open, "TabPlates");
        var button = InTool<Button>(open, "PlatesBody", "PlateImageButton");

        Click(open, button);

        var menu = open.Named<UserControl>("PlatesBody") is PlatesTab tab ? tab.OpenMenu! : null!;
        Assert.Same(button, menu.PlacementTarget);
        var rows = NamePlateMenus.Image(open.Vm);
        Assert.Equal(rows.Count, menu.Items.Count);
        Assert.Equal("Otra imagen o video de la computadora…", ((MenuItem)menu.Items[^1]!).Header);
        menu.Close();
    }

    [AvaloniaFact]
    public void The_section_in_hand_shows_its_clock_and_turns_red_when_over()
    {
        using var open = new OpenWindow();
        // Tall enough for the stopwatch under the section: at the window's own height the status
        // bar covers it, and the click landed on it or not depending on when the layout settled.
        open.Window.Height = 1500;
        ChooseTool(open, "TabTimes");
        var clock = InTool<TextBlock>(open, "TimesBody", "SectionClock");
        var toggle = InTool<Button>(open, "TimesBody", "SectionToggleButton");

        string Shown(Button button) => string.Concat(button.GetVisualDescendants().OfType<TextBlock>()
            .Where(t => t.IsEffectivelyVisible).Select(t => t.Text));

        Assert.Equal("▶ Iniciar", Shown(toggle));
        Click(open, toggle);
        Assert.True(open.Vm.IsSectionRunning);
        Assert.Equal("⏸ Pausar", Shown(toggle));

        open.Vm.IsSectionOvertime = true;
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(Color.Parse("#FF5A5A"), ((ISolidColorBrush)clock.Foreground!).Color);

        // The service stopwatch starts by itself with the first projection.
        var stopwatch = InTool<Button>(open, "TimesBody", "StopwatchToggleButton");
        Assert.True(open.Vm.IsStopwatchRunning);
        Assert.Equal("⏸ Pausar", Shown(stopwatch));
        Click(open, stopwatch);
        Assert.False(open.Vm.IsStopwatchRunning);
        Assert.Equal("▶ Iniciar", Shown(stopwatch));
    }

    private static Control SectionRow(OpenWindow open, int index) =>
        (Control)InTool<ItemsControl>(open, "TimesBody", "SectionsList").ContainerFromIndex(index)!;

    private static T InRow<T>(OpenWindow open, int index, Func<T, bool>? which = null) where T : Control =>
        SectionRow(open, index).GetVisualDescendants().OfType<T>().First(c => which?.Invoke(c) ?? true);

    [AvaloniaFact]
    public void The_sections_are_chosen_edited_moved_and_removed_in_their_rows()
    {
        using var open = new OpenWindow();
        ChooseTool(open, "TabTimes");
        var names = () => open.Vm.MeetingSections.Select(s => s.Name).ToList();
        Assert.Equal(["Alabanza", "Anuncios", "Prédica"], names());
        Assert.True(InRow<RadioButton>(open, 0).IsChecked);

        // The circle chooses the section the timer works with; only one at a time.
        Click(open, InRow<RadioButton>(open, 2));
        Assert.Equal("Prédica", open.Vm.CurrentSectionName);
        Assert.Equal([false, false, true], open.Vm.MeetingSections.Select(s => s.IsCurrent));
        Assert.False(InRow<RadioButton>(open, 0).IsChecked);
        Click(open, InRow<RadioButton>(open, 1));
        Assert.Equal([false, true, false], open.Vm.MeetingSections.Select(s => s.IsCurrent));

        // Name and minutes are taken when the box is left, as in WPF.
        var minutes = Focused(InRow<TextBox>(open, 1, b => b.Classes.Contains("minutes")));
        Assert.Equal("5", minutes.Text);
        minutes.SelectAll();
        Type(open, "12");
        Assert.Equal(5, open.Vm.MeetingSections[1].Minutes);
        var name = Focused(InRow<TextBox>(open, 1, b => b.Classes.Contains("name")));
        Assert.Equal(12, open.Vm.MeetingSections[1].Minutes);
        Assert.Equal("12:00", open.Vm.SectionClockText);
        name.SelectAll();
        Type(open, "Ofrenda");
        Assert.Equal("Anuncios", open.Vm.MeetingSections[1].Name);
        Focused(InRow<TextBox>(open, 0, b => b.Classes.Contains("name")));
        Assert.Equal("Ofrenda", open.Vm.MeetingSections[1].Name);

        Button Sign(int row, string sign) => InRow<Button>(open, row, b => Equals(b.Content, sign));
        Click(open, Sign(1, "▲"));
        Assert.Equal(["Ofrenda", "Alabanza", "Prédica"], names());
        Click(open, Sign(0, "▼"));
        Assert.Equal(["Alabanza", "Ofrenda", "Prédica"], names());
        Click(open, Sign(1, "✕"));
        Assert.Equal(["Alabanza", "Prédica"], names());

        Click(open, InTool<Button>(open, "TimesBody", "AddSectionButton"));
        Assert.Equal(3, open.Vm.MeetingSections.Count);
    }
}
