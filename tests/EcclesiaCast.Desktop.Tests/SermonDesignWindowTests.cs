using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Desktop.Controls;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;
using EcclesiaCast.ScreenSamples;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>The sermon design editor of the Mac (tanda 28n), as WPF's SermonDesignWindow.</summary>
public sealed class SermonDesignWindowTests
{
    private static (SermonDesignWindow Window, SermonDesignEditor Editor) Open(
        Func<string, string?>? askName = null, Func<string, bool?>? askReplace = null)
    {
        var editor = new SermonDesignEditor(DesignerSamples.DesignRequest(), SermonDesignWindow.ColorOf);
        var window = new SermonDesignWindow(editor, ["Arial", "Georgia"], new FakeColorPicker(), askName, askReplace);
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return (window, editor);
    }

    private static T Named<T>(Window window, string name) where T : Control => window.FindControl<T>(name)!;

    private static void Click(Window window, string name)
    {
        Named<Button>(window, name).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaFact]
    public void It_opens_on_the_title_with_the_sermon_drawn_in_its_design()
    {
        var (window, editor) = Open();

        Assert.Equal("Diseño del sermón «La gracia que alcanza»", window.Title);
        Assert.True(Named<RadioButton>(window, "TitleTab").IsChecked);
        Assert.Equal("Diapositiva de título", Named<TextBlock>(window, "KindTitle").Text);
        Assert.False(Named<StackPanel>(window, "PartChooser").IsVisible);
        Assert.Equal($"↺ Volver a «{editor.Request.Design.Name}»", Named<Button>(window, "ResetButton").Content);
        Assert.Equal(editor.Dressed(0)!.MainText, Named<SlideView>(window, "BigView").Slide!.MainText);
        Assert.NotNull(Named<SlideThumbnail>(window, "VerseThumb").Slide);
        Assert.Single(Named<Canvas>(window, "BoxesCanvas").Children.OfType<Avalonia.Controls.Shapes.Rectangle>());
        window.Close();
    }

    [AvaloniaFact]
    public void The_points_tab_offers_its_two_blocks()
    {
        var (window, editor) = Open();

        Named<RadioButton>(window, "PointsTab").IsChecked = true;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal("Diapositiva de puntos", Named<TextBlock>(window, "KindTitle").Text);
        Assert.True(Named<StackPanel>(window, "PartChooser").IsVisible);
        Assert.Equal("Los puntos", Named<RadioButton>(window, "PartB").Content);
        Assert.Equal(SermonPartKind.Heading, editor.Part);

        Named<RadioButton>(window, "PartB").IsChecked = true;
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(SermonPartKind.Body, editor.Part);
        Assert.Equal(editor.Design.Part(SermonPartKind.Body).Size, Named<NumericField>(window, "SizeField").Value);
        Assert.Equal(2, Named<Canvas>(window, "BoxesCanvas").Children.OfType<Avalonia.Controls.Shapes.Rectangle>().Count());
        window.Close();
    }

    [AvaloniaFact]
    public void Looking_changes_nothing_and_saving_untouched_gives_back_the_design()
    {
        var (window, editor) = Open();
        foreach (var tab in new[] { "PointsTab", "VerseTab", "TitleTab" })
        {
            Named<RadioButton>(window, tab).IsChecked = true;
            Dispatcher.UIThread.RunJobs();
        }

        Assert.Equal(editor.Start, editor.Design);
        Click(window, "SaveButton");

        Assert.Same(editor.Request.Design, window.Answer!.Design);
        Assert.False(window.IsVisible);
    }

    [AvaloniaFact]
    public void A_change_in_the_fields_is_drawn_and_saved_as_retouched()
    {
        var (window, editor) = Open();

        Named<NumericField>(window, "SizeField").Value = 150;
        Named<TextBox>(window, "ColorBox").Text = "#FF0000";
        Named<RadioButton>(window, "BarUnder").IsChecked = true;
        Dispatcher.UIThread.RunJobs();

        var part = editor.Design.Part(SermonPartKind.Title);
        Assert.Equal(150, part.Size);
        Assert.Equal("#FF0000", part.Color);
        Assert.Equal(BarPlace.Under, part.BarPlace);
        Assert.Equal("#FF0000", Named<SlideView>(window, "BigView").Slide!.Override!.TextColor);

        Click(window, "SaveButton");
        Assert.EndsWith("(retocado)", window.Answer!.Design.Name, StringComparison.Ordinal);
    }

    [AvaloniaFact]
    public void Going_back_undoes_what_was_changed()
    {
        var (window, editor) = Open();
        Named<CheckBox>(window, "TransparentCheck").IsChecked = true;
        Named<Slider>(window, "TopSlider").Value = 10;
        Dispatcher.UIThread.RunJobs();
        Assert.NotEqual(editor.Start, editor.Design);
        Assert.False(Named<StackPanel>(window, "BackgroundFields").IsEnabled);

        Click(window, "ResetButton");

        Assert.Equal(editor.Start, editor.Design);
        Assert.False(Named<CheckBox>(window, "TransparentCheck").IsChecked);
        window.Close();
    }

    [AvaloniaFact]
    public void Saving_as_a_new_design_asks_the_name_and_about_one_taken()
    {
        var names = new Queue<string?>(["Jóvenes", "Retiro"]);
        var asked = new List<string>();
        var (window, _) = Open(_ => names.Dequeue(), name =>
        {
            asked.Add(name);
            return false;
        });

        Click(window, "SaveNewButton");

        Assert.Equal(["Jóvenes"], asked);
        Assert.Equal("Retiro", window.Answer!.NewName);
        Assert.False(window.IsVisible);
    }

    [AvaloniaFact]
    public void Cancelling_the_name_keeps_the_window_open()
    {
        var (window, _) = Open(_ => null);

        Click(window, "SaveNewButton");

        Assert.Null(window.Answer);
        Assert.True(window.IsVisible);
        window.Close();
    }

    [AvaloniaFact]
    public void Escape_closes_it_without_saving()
    {
        var (window, _) = Open();
        Named<TextBox>(window, "ColorBox").Focus();

        window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();

        Assert.False(window.IsVisible);
        Assert.Null(window.Answer);
    }
}
