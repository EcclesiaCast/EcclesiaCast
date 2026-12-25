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
        Assert.True(scroll.Extent.Height > scroll.Viewport.Height && scroll.Viewport.Height > 100, $"{scroll.Viewport} de {scroll.Extent}");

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
                $"{button.Name}: {left} + {button.Bounds.Width} > {header.Bounds.Width}");
        }
    }

    /// <summary>Review of batch 28y: another output, or another shape of the same one, with the tab open.</summary>
    [AvaloniaFact]
    public void The_preview_follows_another_shape_of_the_output_at_once()
    {
        using var open = OpenPlates(1100);
        var preview = PlatePreview(open);
        open.Vm.NamePlateName = "Ana Ruiz";
        var before = open.Vm.SelectedDisplay;
        foreach (var (width, height) in new[] { (1152, 768), (1080, 1920), (1920, 1080) })
        {
            var led = new Presentation.ViewModels.DisplayOption(
                new Core.Displays.DisplayInfo($"LED{width}", 0, 0, width, height, IsPrimary: false), "LED");
            open.Vm.Displays.Add(led);
            open.Vm.SelectedDisplay = led;
            ScreenBenchTests.Settle();

            // The box falls on whole pixels.
            Assert.InRange(preview.Bounds.Width / preview.Bounds.Height, (double)width / height * 0.985, (double)width / height * 1.015);
            Assert.Equal((double)width / height, preview.CanvasInUse.Ratio, 2);
            Assert.True(preview.Bounds.Height <= 220.5);
            Assert.Equal("Ana Ruiz", preview.NamePlate?.Name);
        }

        open.Vm.SelectedDisplay = before;
        ScreenBenchTests.Settle();
    }

    /// <summary>As in WPF: what is on the screen changes with «Mostrar», not while it is being written.</summary>
    [AvaloniaFact]
    public void Editing_the_plate_on_the_screen_changes_it_there_only_with_Mostrar()
    {
        using var open = OpenPlates(1400);
        var saved = open.Vm.SavedNamePlates[0];
        var count = open.Vm.SavedNamePlates.Count;
        open.Vm.ShowSavedNamePlateCommand.Execute(saved);
        var live = open.Named<ProjectedView>("LiveView").SlideView;
        Click(open, RowButton(open, saved, "Cargar esta placa arriba para cambiarla"));

        InTool<Slider>(open, "PlatesBody", "PlateSizeSlider").Value = 150;
        open.Vm.NamePlateName = "Otro nombre";
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(saved.Size, live.NamePlate!.Size);
        Assert.Equal(saved.Name, live.NamePlate.Name);
        Assert.Equal(150, PlatePreview(open).NamePlate!.Size);

        Click(open, InTool<Button>(open, "PlatesBody", "PlateShowButton"));
        Assert.Equal(150, live.NamePlate!.Size);
        Assert.Equal("Otro nombre", live.NamePlate.Name);
        Assert.Equal(count, open.Vm.SavedNamePlates.Count);
        Assert.Equal(150, open.Vm.SavedNamePlates[0].Size);
        open.Vm.HideNamePlateCommand.Execute(null);
    }

    /// <summary>
    /// Review of batch 28y: at every width of the panel and coming from every
    /// tab, the buttons of the songs and the sermons stay inside it.
    /// </summary>
    [AvaloniaTheory]
    [InlineData(200, "es")]
    [InlineData(230, "es")]
    [InlineData(270, "es")]
    [InlineData(420, "es")]
    [InlineData(200, "en")]
    [InlineData(200, "it")]
    [InlineData(200, "pt-BR")]
    [InlineData(270, "qps-ploc")]
    [InlineData(420, "qps-ploc")]
    public void The_header_keeps_its_buttons_inside_whatever_tab_it_comes_from(double panel, string language)
    {
        using var _ = new LanguageSettingsTests.InLanguage(language);
        using var open = new OpenWindow();
        open.Window.Width = 1366;
        open.Window.Height = 768;
        var column = open.Named<Grid>("MainArea").ColumnDefinitions[0];
        var songs = SongsOf(open);
        var header = songs.FindControl<DockPanel>("SongsHeaderRow")!;

        void Fits(string when)
        {
            ScreenBenchTests.Settle();
            foreach (var button in header.GetVisualDescendants().OfType<Button>().Where(b => b.IsEffectivelyVisible))
            {
                var left = button.TranslatePoint(new Point(0, 0), header)!.Value.X;
                Assert.True(left >= -0.5 && left + button.Bounds.Width <= header.Bounds.Width + 0.5,
                    $"{when}, {panel}: {Avalonia.Automation.AutomationProperties.GetName(button)} {left} + {button.Bounds.Width} > {header.Bounds.Width}");
            }
        }

        // From wide to the width of the test: the words of the buttons come and go.
        column.Width = new GridLength(520);
        ScreenBenchTests.Settle();
        column.Width = new GridLength(panel);
        Fits("Canciones");
        open.Vm.ChooseSermonsTabCommand.Execute(null);
        Fits("Sermones desde Canciones");
        column.Width = new GridLength(520);
        ScreenBenchTests.Settle();
        column.Width = new GridLength(panel);
        Fits("Sermones angostado");
        open.Vm.ShowBibleTabCommand.Execute(null);
        ScreenBenchTests.Settle();
        open.Vm.ChooseSermonsTabCommand.Execute(null);
        Fits("Sermones desde Biblia");
        open.Vm.ShowSongsTabCommand.Execute(null);
        Fits("Canciones desde Sermones");
    }

    /// <summary>
    /// Review of batch 28y: the other tests of the tab use a tall window; on a
    /// notebook every button of the last of many plates is reached by scrolling.
    /// </summary>
    [AvaloniaFact]
    public void With_many_plates_the_buttons_of_the_last_one_are_reached_at_1366x768()
    {
        using var open = new OpenWindow();
        open.Window.Width = 1366;
        open.Window.Height = 768;
        ChooseTool(open, "TabPlates");
        for (var i = 1; i <= 25; i++)
        {
            open.Vm.NamePlateName = $"Persona {i}";
            open.Vm.SaveNamePlateCommand.Execute(null);
        }

        ScreenBenchTests.Settle();
        var scroll = InTool<ScrollViewer>(open, "PlatesBody", "PlatesScroll");
        scroll.ScrollToEnd();
        ScreenBenchTests.Settle();
        var last = open.Vm.SavedNamePlates[^1];
        var buttons = PlatesList(open).ContainerFromItem(last)!.GetVisualDescendants().OfType<Button>()
            .Where(b => b.IsEffectivelyVisible).ToList();
        Assert.NotEmpty(buttons);
        bool Reached(Button button) =>
            open.Window.InputHitTest(Middle(open, button)) is Visual hit && (hit == button || button.IsVisualAncestorOf(hit));

        // The hit test reads what was last drawn, which can still be the list before the scroll.
        for (var tick = 0; tick < 20 && !buttons.All(Reached); tick++)
        {
            Thread.Sleep(20);
            ScreenBenchTests.Settle();
        }

        foreach (var button in buttons)
        {
            Assert.True(Reached(button), $"{ToolTip.GetTip(button)}: no se llega");
        }

        // And the button that shows what is written, right after its pencil.
        Click(open, RowButton(open, last, "Cargar esta placa arriba para cambiarla"));
        ScreenBenchTests.Settle();
        Assert.Equal(0, scroll.Offset.Y);
        Assert.Equal(last.Name, open.Vm.NamePlateName);
        var show = InTool<Button>(open, "PlatesBody", "PlateShowButton");
        show.BringIntoView();
        ScreenBenchTests.Settle();
        Click(open, show);
        Assert.Equal(last.Name, open.Named<ProjectedView>("LiveView").SlideView.NamePlate?.Name);
        open.Vm.HideNamePlateCommand.Execute(null);
    }
}
