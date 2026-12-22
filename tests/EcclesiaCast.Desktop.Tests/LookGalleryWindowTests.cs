using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Avalonia.Threading;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Desktop.Controls;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.ScreenSamples;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>The gallery of looks of the Mac (tanda 28n), as WPF's LookGalleryWindow.</summary>
public sealed class LookGalleryWindowTests
{
    private static LookGalleryWindow Open()
    {
        var window = new LookGalleryWindow(DesignerSamples.GalleryRequest());
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return window;
    }

    private static T Named<T>(Window window, string name) where T : Control => window.FindControl<T>(name)!;

    private static List<LookGalleryCard> Rows(LookGalleryWindow window) =>
        Named<ListBox>(window, "CardsList").Items.Cast<LookGalleryCard>().ToList();

    private static void Click(Control control)
    {
        control.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaFact]
    public void It_opens_on_the_design_on_now_with_the_cards_under_their_headings()
    {
        var window = Open();
        var rows = Rows(window);
        var list = Named<ListBox>(window, "CardsList");

        Assert.Equal("Diseño del sermón «La gracia que alcanza»", window.Title);
        Assert.Equal("DISEÑOS", Named<TextBlock>(window, "CardsTitle").Text);
        Assert.False(rows[0].IsCard);
        Assert.Equal(window.Model.Groups().Select(g => g.Group), rows.Where(r => !r.IsCard).Select(r => r.Header));
        Assert.Equal(window.Model.Cards.Count, rows.Count(r => r.IsCard));
        Assert.True(((LookGalleryCard)list.SelectedItem!).IsOn);
        Assert.Equal("Ya está puesto", Named<TextBlock>(window, "ApplyText").Text);
        Assert.False(Named<Button>(window, "ApplyButton").IsEnabled);
        Assert.True(Named<Border>(window, "ShownOnBadge").IsVisible);
        Assert.All(rows.Where(r => r.IsCard), r => Assert.NotNull(r.Preview));
        Assert.Equal(window.Model.Request.Slides.Count, Named<ItemsControl>(window, "SamplesList").ItemCount);
        window.Close();
    }

    [AvaloniaFact]
    public void Choosing_another_card_and_using_it_answers_it()
    {
        var window = Open();
        var other = Rows(window).First(r => r.IsCard && !r.IsOn && r.Choice!.Kind == LookKind.Design);

        Named<ListBox>(window, "CardsList").SelectedItem = other;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal($"Usar «{other.Name}»", Named<TextBlock>(window, "ApplyText").Text);
        Assert.Equal(other.Name, Named<TextBlock>(window, "ShownName").Text);
        Assert.Same(other.Choice!.Theme, Named<SlideView>(window, "BigView").Slide!.Theme);
        Click(Named<Button>(window, "ApplyButton"));

        Assert.Same(other.Choice, window.Answer!.Choice);
        Assert.False(window.Answer.Retouch);
        Assert.False(window.IsVisible);
    }

    [AvaloniaFact]
    public void Retouching_answers_the_card_chosen_and_asks_to_retouch()
    {
        var window = Open();

        Assert.Equal("Retocar el diseño…", Named<TextBlock>(window, "RetouchText").Text);
        Click(Named<Button>(window, "RetouchButton"));

        Assert.True(window.Answer!.Retouch);
        Assert.True(window.Answer.Choice.IsOn);
    }

    [AvaloniaFact]
    public void A_sample_shows_its_slide_big_and_on_every_card()
    {
        var window = Open();
        var samples = Named<ItemsControl>(window, "SamplesList");
        var second = (LookGallerySample)samples.Items[1]!;
        var button = samples.ContainerFromIndex(1)!.GetVisualDescendants().OfType<Button>().First();

        Click(button);

        Assert.True(second.IsFocused);
        Assert.Equal(1, window.Model.Focus);
        Assert.Equal(second.Slide.Content.MainText, Named<SlideView>(window, "BigView").Slide!.MainText);
        Assert.All(Rows(window).Where(r => r.IsCard), r => Assert.Equal(second.Slide.Content.MainText, r.Preview!.MainText));
        window.Close();
    }

    [AvaloniaFact]
    public void Without_background_the_card_on_can_be_used_and_stays_chosen()
    {
        var window = Open();

        Named<CheckBox>(window, "WithoutBackgroundCheck").IsChecked = true;
        Dispatcher.UIThread.RunJobs();

        var chosen = (LookGalleryCard)Named<ListBox>(window, "CardsList").SelectedItem!;
        Assert.True(chosen.IsOn);
        Assert.True(chosen.Choice!.Theme.TransparentBackground);
        Assert.True(Named<Button>(window, "ApplyButton").IsEnabled);
        window.Close();
    }

    [AvaloniaFact]
    public void Escape_closes_it_without_choosing()
    {
        var window = Open();

        window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();

        Assert.False(window.IsVisible);
        Assert.Null(window.Answer);
    }
}
