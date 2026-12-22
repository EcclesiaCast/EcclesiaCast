using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Desktop.Controls;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>The options of the ready designs in the name plate designer (batch 28m).</summary>
public sealed partial class DialogKeyTests
{
    [AvaloniaFact]
    public void Walking_every_ready_style_including_the_designs_and_saving_changes_nothing()
    {
        var (window, vm, _, closed) = Plates();

        for (var index = 0; index < NamePlateStyle.Presets.Count; index++)
        {
            Named<ListBox>(window, "StyleList").SelectedIndex = index;
            Dispatcher.UIThread.RunJobs();
        }

        DialogWindowTests.Press(window, "Guardar");

        Assert.True(closed());
        // The fields read back what each style had: its design, colours, icon, label and fonts too.
        Assert.Equal(NamePlateStyle.Presets.Select(s => s.Clamped()), vm.Design.Styles.Select(s => s.Clamped()));
    }

    [AvaloniaFact]
    public void The_options_of_a_design_show_with_its_values_and_the_classic_ones_hide()
    {
        var (window, _, _, _) = Plates();
        var list = Named<ListBox>(window, "StyleList");
        var classic = Named<StackPanel>(window, "DesignOptions");

        // «Moderna»: the classic drawing, built piece by piece.
        Assert.False(classic.IsVisible);
        Assert.True(Named<DockPanel>(window, "AccentWhereRow").IsVisible);
        Assert.True(Named<DockPanel>(window, "HeightRow").IsVisible);

        list.SelectedIndex = NamePlateStyle.Presets.ToList().FindIndex(s => s.Name == "Evento");
        Dispatcher.UIThread.RunJobs();
        var evento = NamePlateStyle.Presets.Single(s => s.Name == "Evento");

        Assert.True(classic.IsVisible);
        Assert.False(Named<DockPanel>(window, "AccentWhereRow").IsVisible);
        Assert.False(Named<DockPanel>(window, "HeightRow").IsVisible);
        Assert.False(Named<CheckBox>(window, "NameOnAccentCheck").IsVisible);
        Assert.Equal((int)NamePlateDesign.Event, Named<ComboBox>(window, "DesignBox").SelectedIndex);
        Assert.Equal(evento.AccentColor2, Named<TextBox>(window, "Accent2Box").Text);
        Assert.Equal(evento.ExtraColor, Named<TextBox>(window, "ExtraBox").Text);
        Assert.Equal((int)NamePlateIcon.Christmas, Named<ComboBox>(window, "IconBox").SelectedIndex);
        Assert.Equal(evento.RoleFontFamily, Named<ComboBox>(window, "RoleFontBox").Text);
        Assert.True(Named<CheckBox>(window, "RoundCheck").IsChecked);
        Assert.Equal(100, Named<NumericField>(window, "ScaleField").Value);
        window.Close();
    }

    [AvaloniaFact]
    public void An_option_of_a_design_goes_to_the_style_and_the_preview_draws_the_design()
    {
        var (window, vm, _, _) = Plates();

        Named<ComboBox>(window, "DesignBox").SelectedIndex = (int)NamePlateDesign.Message;
        Named<TextBox>(window, "TagBox").Text = "El mensaje";
        Named<ComboBox>(window, "IconBox").SelectedIndex = (int)NamePlateIcon.Cross;
        Named<NumericField>(window, "ScaleField").Value = 130;
        Named<CheckBox>(window, "RoundCheck").IsChecked = true;
        Dispatcher.UIThread.RunJobs();

        var style = vm.Selected;
        Assert.Equal(NamePlateDesign.Message, style.Design);
        Assert.Equal("El mensaje", style.DefaultTag);
        Assert.Equal(NamePlateIcon.Cross, style.Icon);
        Assert.Equal(130, style.Scale);
        Assert.True(style.RoundPhoto);
        Assert.True(Named<StackPanel>(window, "DesignOptions").IsVisible);

        // The preview of the designer draws the ready design, not the classic card.
        var preview = Named<SlideView>(window, "Preview");
        Assert.Equal(NamePlateDesign.Message, preview.NamePlate!.Style!.Design);
        window.Close();
    }
}
