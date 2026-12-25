using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Desktop.Controls;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>
/// The preview, the size of one plate, the picture or the QR code and the single
/// scroll of the «Placas» tab (batch 28y).
/// </summary>
public sealed partial class MainWindowTests
{
    private const string Social = "Redes con QR";

    private static OpenWindow OpenPlates(int height = 900)
    {
        var open = new OpenWindow();
        open.Window.Height = height;
        ChooseTool(open, "TabPlates");
        ScreenBenchTests.Settle();
        return open;
    }

    private static SlideView PlatePreview(OpenWindow open) => InTool<SlideView>(open, "PlatesBody", "PlatePreview");

    [AvaloniaFact]
    public void The_preview_draws_the_plate_being_written_only_while_the_tab_is_up()
    {
        using var open = new OpenWindow();
        Assert.Null(PlatePreview(open).NamePlate);

        ChooseTool(open, "TabPlates");
        Assert.Equal("Juan Pérez", PlatePreview(open).NamePlate?.Name);

        open.Vm.NamePlateName = "Ana Ruiz";
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("Ana Ruiz", PlatePreview(open).NamePlate?.Name);
        // Writing it puts nothing on the screen.
        Assert.False(open.Vm.IsNamePlateActive);
        Assert.Null(open.Named<ProjectedView>("LiveView").SlideView.NamePlate);

        ChooseTool(open, "TabNotes");
        Assert.Null(PlatePreview(open).NamePlate);
        ChooseTool(open, "TabPlates");
        Assert.Equal("Ana Ruiz", PlatePreview(open).NamePlate?.Name);
    }

    [AvaloniaFact]
    public void The_preview_has_the_shape_of_the_output()
    {
        using var open = OpenPlates(1100);
        var preview = PlatePreview(open);

        Assert.Equal(open.Vm.OutputAspectRatio, preview.Bounds.Width / preview.Bounds.Height, 1);
        Assert.True(preview.Bounds.Height <= 220.5);
    }

    [AvaloniaFact]
    public void The_size_is_of_that_plate_and_goes_with_it_when_saved()
    {
        using var open = OpenPlates(1400);
        var size = InTool<Slider>(open, "PlatesBody", "PlateSizeSlider");
        var text = InTool<TextBlock>(open, "PlatesBody", "PlateSizeText");
        Assert.Equal(100, size.Value);
        Assert.Equal(100, open.Vm.NamePlateSize);
        var first = open.Vm.SavedNamePlates[0];
        var second = open.Vm.SavedNamePlates[1];

        Click(open, RowButton(open, first, "Cargar esta placa arriba para cambiarla"));
        size.Value = 130;
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(130, open.Vm.NamePlateSize);
        Assert.Equal("130 %", text.Text);
        Assert.Equal(130, PlatePreview(open).NamePlate?.Size);

        // Another plate with the size half changed: it is not taken to it, nor written on the first.
        Click(open, RowButton(open, second, "Cargar esta placa arriba para cambiarla"));
        Assert.Equal(second.Size, size.Value);
        Assert.Equal(first.Size, open.Vm.SavedNamePlates[0].Size);
        Assert.Equal(second.Size, open.Vm.SavedNamePlates[1].Size);

        size.Value = 75;
        Dispatcher.UIThread.RunJobs();
        Click(open, InTool<Button>(open, "PlatesBody", "PlateSaveButton"));
        Assert.Equal(75, open.Vm.SavedNamePlates[1].Size);
        Assert.Equal(first.Size, open.Vm.SavedNamePlates[0].Size);
        Assert.Equal(100, size.Value);
    }

    [AvaloniaFact]
    public void A_picture_and_a_QR_code_turn_each_other_off()
    {
        using var open = OpenPlates(1400);
        var choose = InTool<Button>(open, "PlatesBody", "PlateImageButton");
        var link = InTool<TextBox>(open, "PlatesBody", "PlateLinkBox");
        open.Vm.NamePlateStyleName = Social;
        open.Vm.NamePlateImagePath = null;
        Dispatcher.UIThread.RunJobs();
        Assert.True(link.IsVisible);
        Assert.True(link.IsEnabled);
        Assert.True(choose.IsEnabled);

        link.Text = Link;
        Dispatcher.UIThread.RunJobs();
        Assert.False(choose.IsEnabled);
        Assert.Contains("borrá el enlace", ToolTip.GetTip(choose) as string);
        Assert.True(ToolTip.GetShowOnDisabled(choose));

        link.Text = "";
        Dispatcher.UIThread.RunJobs();
        Assert.True(choose.IsEnabled);

        open.Vm.NamePlateImagePath = "logo.png";
        Dispatcher.UIThread.RunJobs();
        Assert.False(link.IsEnabled);
        Assert.Contains("Con imagen no va QR", ToolTip.GetTip(link) as string);
        Assert.True(ToolTip.GetShowOnDisabled(link));
        Assert.True(choose.IsEnabled);

        Click(open, InTool<Button>(open, "PlatesBody", "PlateClearImageButton"));
        Assert.True(link.IsEnabled);
    }

    [AvaloniaTheory]
    [InlineData("qr")]
    [InlineData("imagen")]
    [InlineData("nada")]
    public void The_plate_on_the_screen_carries_its_picture_its_code_or_neither(string carries)
    {
        using var open = OpenPlates(1400);
        var picture = Path.Combine(Path.GetTempPath(), $"placa-{Guid.NewGuid():N}.png");
        using (var made = new Avalonia.Media.Imaging.RenderTargetBitmap(new PixelSize(8, 8)))
            made.Save(picture, Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default);
        open.Vm.NamePlateStyleName = Social;
        open.Vm.NamePlateName = "Ana Ruiz";
        open.Vm.NamePlateLink = carries == "qr" ? Link : "";
        open.Vm.NamePlateImagePath = carries == "imagen" ? picture : null;
        Dispatcher.UIThread.RunJobs();

        Click(open, InTool<Button>(open, "PlatesBody", "PlateShowButton"));
        var shown = open.Named<ProjectedView>("LiveView").SlideView.NamePlate!;

        var screen = new Window { Width = 1280, Height = 720, Content = new SlideView { NamePlate = shown } };
        screen.Show();
        ScreenBenchTests.Settle();
        var codes = QrPixels.CodesIn(screen);
        if (carries == "qr")
            QrPixels.Reads(screen, Assert.Single(codes), Link);
        else
            Assert.Empty(codes);
        Assert.Equal(carries == "imagen", shown.HasImage);
        screen.Close();
        open.Vm.HideNamePlateCommand.Execute(null);
        File.Delete(picture);
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void One_scroll_holds_everything_and_editing_a_plate_goes_to_the_top(bool fromMenu)
    {
        using var open = OpenPlates(700);
        var scroll = InTool<ScrollViewer>(open, "PlatesBody", "PlatesScroll");
        var list = PlatesList(open);
        Assert.True(scroll.Extent.Height > scroll.Viewport.Height);
        // The list has no scroll of its own.
        var own = list.GetVisualDescendants().OfType<ScrollViewer>().First();
        Assert.True(own.Extent.Height <= own.Viewport.Height + 0.5);

        scroll.ScrollToEnd();
        ScreenBenchTests.Settle();
        Assert.True(scroll.Offset.Y > 0);
        var plate = open.Vm.SavedNamePlates[^1];

        if (fromMenu)
        {
            var tab = InTool<ScrollViewer>(open, "PlatesBody", "PlatesScroll").FindAncestorOfType<PlatesTab>()!;
            var row = (ListBoxItem)list.ContainerFromItem(plate)!;
            var at = row.TranslatePoint(new Point(20, row.Bounds.Height / 2), open.Window)!.Value;
            TestMouse.Click(open.Window, at, MouseButton.Right);
            Dispatcher.UIThread.RunJobs();
            var edit = tab.OpenRowMenu!.Items.OfType<MenuItem>().Single(m => m.Header as string == "Editar");
            edit.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(MenuItem.ClickEvent));
            tab.OpenRowMenu.Close();
        }
        else
        {
            Click(open, RowButton(open, plate, "Cargar esta placa arriba para cambiarla"));
        }

        ScreenBenchTests.Settle();
        Assert.Equal(0, scroll.Offset.Y);
    }

    [AvaloniaFact]
    public void The_wheel_over_the_saved_plates_moves_the_whole_tab()
    {
        using var open = OpenPlates(700);
        var scroll = InTool<ScrollViewer>(open, "PlatesBody", "PlatesScroll");
        scroll.ScrollToEnd();
        ScreenBenchTests.Settle();
        var bottom = scroll.Offset.Y;
        var list = PlatesList(open);
        var row = (ListBoxItem)list.ContainerFromItem(open.Vm.SavedNamePlates[^1])!;
        var at = row.TranslatePoint(new Point(20, row.Bounds.Height / 2), open.Window)!.Value;

        open.Window.MouseWheel(at, new Vector(0, 1));
        ScreenBenchTests.Settle();

        Assert.True(scroll.Offset.Y < bottom);
    }

    [AvaloniaTheory]
    [InlineData("es")]
    [InlineData("en")]
    [InlineData("it")]
    [InlineData("pt-BR")]
    [InlineData("qps-ploc")]
    public void Nothing_of_the_plates_is_cut_at_1366x768(string language)
    {
        using var _ = new LanguageSettingsTests.InLanguage(language);
        using var open = new OpenWindow();
        open.Window.Width = 1366;
        open.Window.Height = 768;
        ChooseTool(open, "TabPlates");
        open.Vm.NamePlateStyleName = Social;
        open.Vm.NamePlateName = "Ana Ruiz";
        ScreenBenchTests.Settle();
        var scroll = InTool<ScrollViewer>(open, "PlatesBody", "PlatesScroll");

        foreach (var control in scroll.GetVisualDescendants().OfType<Control>()
                     .Where(c => c is Button or TextBox or CheckBox or ComboBox or Slider && c.IsEffectivelyVisible
                                 && c.FindAncestorOfType<ComboBox>() is null))
        {
            var left = control.TranslatePoint(new Point(0, 0), scroll)!.Value.X;
            Assert.True(left >= -0.5 && left + control.Bounds.Width <= scroll.Bounds.Width + 0.5,
                $"{control.GetType().Name} {control.Name}: {left} + {control.Bounds.Width} > {scroll.Bounds.Width}");
        }
    }

    [AvaloniaTheory]
    [InlineData("es")]
    [InlineData("en")]
    [InlineData("it")]
    [InlineData("pt-BR")]
    [InlineData("qps-ploc")]
    public void The_header_of_the_sermons_fits_with_the_QR_button(string language)
    {
        using var _ = new LanguageSettingsTests.InLanguage(language);
        using var open = new OpenWindow();
        open.Window.Width = 1366;
        open.Window.Height = 768;
        open.Vm.ChooseSermonsTabCommand.Execute(null);
        ScreenBenchTests.Settle();
        open.Window.UpdateLayout();
        var songs = SongsOf(open);
        var header = songs.FindControl<DockPanel>("SongsHeaderRow")!;

        foreach (var button in header.GetVisualDescendants().OfType<Button>().Where(b => b.IsEffectivelyVisible))
        {
            var left = button.TranslatePoint(new Point(0, 0), header)!.Value.X;
            Assert.True(left >= -0.5 && left + button.Bounds.Width <= header.Bounds.Width + 0.5,
                $"{button.Name}: {left} + {button.Bounds.Width} > {header.Bounds.Width}" + string.Join("", header.Children.Select(c => $" [{c.Bounds} want {c.DesiredSize} m {c.IsMeasureValid} a {c.IsArrangeValid}]")) + $" hdr {header.IsMeasureValid} {header.IsArrangeValid} {header.DesiredSize}");
        }
    }
}
