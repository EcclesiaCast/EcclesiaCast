using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.VisualTree;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Desktop.Controls;
using EcclesiaCast.Desktop.Services;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;
using EcclesiaCast.ScreenSamples;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>«Anuncio con QR» (batch 28y): the window, every way into it and the code on the screen.</summary>
public sealed partial class MainWindowTests
{
    private const string Link = "https://ecclesiacast.org/ofrendas?pago=semanal";

    private static QrAnnouncementWindow ShowQr(
        bool onlyCode = false, string content = "", Func<string, bool>? confirm = null)
    {
        var window = new QrAnnouncementWindow(onlyCode, content, confirm);
        window.Show();
        ScreenBenchTests.Settle();
        return window;
    }

    private static T Of<T>(Window window, string name) where T : Control =>
        window.FindControl<T>(name) ?? throw new InvalidOperationException(name);

    private static void Push(Window window, string button)
    {
        Of<Button>(window, button).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Dispatcher.UIThread.RunJobs();
    }

    private static void Write(Window window, string name, string text)
    {
        var box = Of<TextBox>(window, name);
        box.Focus();
        box.SelectAll();
        window.KeyTextInput(text);
        Dispatcher.UIThread.RunJobs();
    }

    private static void PressKey(Window window, PhysicalKey key)
    {
        window.KeyPressQwerty(key, RawInputModifiers.None);
        if (window.IsVisible) // Enter and Esc close it on the way down
            window.KeyReleaseQwerty(key, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
    }

    private static SavedQrs LoadSavedQrs(params (string Name, string Content)[] codes)
    {
        SavedQrSettings.Load(new MemorySettings());
        foreach (var (name, content) in codes)
            SavedQrSettings.Current!.Save(name, content);
        return SavedQrSettings.Current!;
    }

    [AvaloniaFact]
    public void The_window_starts_with_the_title_of_the_offering_and_no_code()
    {
        LoadSavedQrs();
        var window = ShowQr();

        Assert.Equal("Anuncio con QR", window.Title);
        Assert.Equal("Tiempo de ofrendas", Of<TextBox>(window, "TitleBox").Text);
        Assert.True(Of<TextBox>(window, "TitleBox").IsFocused);
        Assert.False(Of<StackPanel>(window, "SavedPanel").IsVisible);
        Assert.False(Of<StackPanel>(window, "KeepPanel").IsVisible);
        Assert.True(Of<TextBlock>(window, "NoCodeText").IsVisible);
        Assert.Empty(QrPixels.CodesIn(window));
        window.Close();
    }

    [AvaloniaFact]
    public void The_code_is_drawn_as_the_link_is_typed_and_can_be_read()
    {
        LoadSavedQrs();
        var window = ShowQr();

        Write(window, "ContentBox", Link);
        Assert.False(Of<TextBlock>(window, "NoCodeText").IsVisible);
        QrPixels.Reads(window, Assert.Single(QrPixels.CodesIn(window)), Link);

        Of<TextBox>(window, "ContentBox").Text = "   ";
        Dispatcher.UIThread.RunJobs();
        Assert.True(Of<TextBlock>(window, "NoCodeText").IsVisible);
        Assert.Empty(QrPixels.CodesIn(window));
        window.Close();
    }

    [AvaloniaFact]
    public void A_very_long_link_still_has_a_code_that_reads()
    {
        LoadSavedQrs();
        var window = ShowQr();
        var long600 = "https://ejemplo.org/" + new string('a', 580);

        Write(window, "ContentBox", long600);
        Assert.Equal(600, Of<TextBox>(window, "ContentBox").Text!.Length);
        QrPixels.Reads(window, Assert.Single(QrPixels.CodesIn(window)), long600);
        window.Close();
    }

    [AvaloniaFact]
    public void Accept_says_what_is_missing_and_stays_open()
    {
        LoadSavedQrs();
        var window = ShowQr();
        var problem = Of<TextBlock>(window, "ProblemText");

        Of<TextBox>(window, "TitleBox").Text = "  ";
        Push(window, "AcceptButton");
        Assert.Equal("Escribí un título.", problem.Text);
        Assert.True(problem.IsVisible);

        Of<TextBox>(window, "TitleBox").Text = "Ofrendas";
        Push(window, "AcceptButton");
        Assert.Equal("Escribí el enlace o el texto del QR, o elegí uno guardado.", problem.Text);

        // Typing the link takes the warning away.
        Write(window, "ContentBox", Link);
        Assert.False(problem.IsVisible);

        Of<CheckBox>(window, "KeepCheck").IsChecked = true;
        Dispatcher.UIThread.RunJobs();
        Assert.True(Of<StackPanel>(window, "KeepPanel").IsVisible);
        Push(window, "AcceptButton");
        Assert.Equal("Poné un nombre para guardar el QR.", problem.Text);
        Assert.False(window.Accepted);
        Assert.True(window.IsVisible);
        window.Close();
    }

    [AvaloniaFact]
    public void Enter_accepts_and_keeps_the_code_under_its_name_only_when_asked()
    {
        var saved = LoadSavedQrs();
        var window = ShowQr();
        Write(window, "ContentBox", "  " + Link + " ");
        Of<CheckBox>(window, "KeepCheck").IsChecked = true;
        Dispatcher.UIThread.RunJobs();
        Write(window, "NameBox", "QR de ofrendas");
        Of<TextBox>(window, "TextField").Text = "Gracias\r\npor sembrar ";

        PressKey(window, PhysicalKey.Enter);

        Assert.True(window.Accepted);
        Assert.Equal(new QrAnnouncementAnswer("Tiempo de ofrendas", "Gracias\npor sembrar", Link), window.Answer);
        Assert.Equal(new SavedQr("QR de ofrendas", Link), Assert.Single(saved.All));
    }

    [AvaloniaTheory]
    [InlineData("escape")]
    [InlineData("cancel")]
    [InlineData("cross")]
    public void Cancelling_keeps_nothing_even_with_the_box_to_keep_ticked(string way)
    {
        var saved = LoadSavedQrs();
        var window = ShowQr();
        var closed = false;
        window.Closed += (_, _) => closed = true;
        Write(window, "ContentBox", Link);
        Of<CheckBox>(window, "KeepCheck").IsChecked = true;
        Of<TextBox>(window, "NameBox").Text = "A medio escribir";
        Dispatcher.UIThread.RunJobs();

        if (way == "escape")
            PressKey(window, PhysicalKey.Escape);
        else if (way == "cancel")
            Push(window, "CancelButton");
        else
            window.Close();
        Dispatcher.UIThread.RunJobs();

        Assert.True(closed);
        Assert.False(window.Accepted);
        Assert.Empty(saved.All);
    }

    [AvaloniaFact]
    public void A_saved_code_is_chosen_typed_over_and_deleted_only_after_asking()
    {
        var saved = LoadSavedQrs(("Instagram", "https://instagram.com/iglesia"), ("Ofrendas", Link));
        var answer = false;
        var asked = new List<string>();
        var window = ShowQr(confirm: name => { asked.Add(name); return answer; });
        var combo = Of<ComboBox>(window, "SavedCombo");
        var delete = Of<Button>(window, "DeleteButton");
        var keep = Of<CheckBox>(window, "KeepCheck");
        Assert.True(Of<StackPanel>(window, "SavedPanel").IsVisible);
        Assert.False(delete.IsEnabled);

        keep.IsChecked = true;
        combo.SelectedIndex = 1;
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(Link, Of<TextBox>(window, "ContentBox").Text);
        Assert.False(keep.IsChecked);
        Assert.True(delete.IsEnabled);
        QrPixels.Reads(window, Assert.Single(QrPixels.CodesIn(window)), Link);

        // A link typed over it is no longer that one.
        Write(window, "ContentBox", "https://otro.org");
        Assert.Null(combo.SelectedItem);
        Assert.False(delete.IsEnabled);

        combo.SelectedIndex = 0;
        Dispatcher.UIThread.RunJobs();
        Push(window, "DeleteButton");
        Assert.Equal(["Instagram"], asked);
        Assert.Equal(2, saved.All.Count);

        answer = true;
        Push(window, "DeleteButton");
        Assert.Equal("Ofrendas", Assert.Single(saved.All).Name);
        Assert.Null(combo.SelectedItem);
        Assert.False(delete.IsEnabled);
        window.Close();
    }

    [AvaloniaFact]
    public void Changing_the_link_of_a_slide_asks_only_for_the_code()
    {
        LoadSavedQrs(("Ofrendas", Link));
        var window = ShowQr(onlyCode: true, content: Link);

        Assert.Equal("Cambiar el QR", window.Title);
        Assert.False(Of<StackPanel>(window, "WordsPanel").IsVisible);
        Assert.True(Of<TextBox>(window, "ContentBox").IsFocused);
        Assert.Equal("Ofrendas", (Of<ComboBox>(window, "SavedCombo").SelectedItem as SavedQr)?.Name);

        Write(window, "ContentBox", "https://otro.org");
        Push(window, "AcceptButton");
        Assert.True(window.Accepted);
        Assert.Equal("https://otro.org", window.Answer.Content);
    }

    [AvaloniaTheory]
    [InlineData("es")]
    [InlineData("en")]
    [InlineData("it")]
    [InlineData("pt-BR")]
    [InlineData("qps-ploc")]
    public void The_window_has_nothing_cut_in_any_language(string language)
    {
        using var _ = new LanguageSettingsTests.InLanguage(language);
        LoadSavedQrs(("Un nombre de QR bastante largo para que no entre en la lista entera de ninguna forma", Link));
        var window = ShowQr(content: Link);
        Of<CheckBox>(window, "KeepCheck").IsChecked = true;
        Push(window, "AcceptButton");
        ScreenBenchTests.Settle();

        Assert.True(window.Bounds.Height <= 700, $"La ventana mide {window.Bounds.Height} de alto");
        foreach (var control in window.GetVisualDescendants().OfType<Control>()
                     .Where(c => c is Button or TextBox or CheckBox or ComboBox or TextBlock && c.IsEffectivelyVisible
                                 && c.Bounds.Width > 0 && c.FindAncestorOfType<ComboBox>() is null
                                 && c.FindAncestorOfType<TextBox>() is null))
        {
            var corner = control.TranslatePoint(new Point(control.Bounds.Width, control.Bounds.Height), window)!.Value;
            Assert.True(corner.X <= window.Bounds.Width + 0.5 && corner.Y <= window.Bounds.Height + 0.5,
                $"{control.GetType().Name} {control.Name} queda afuera: {corner}");
        }

        window.Close();
    }

    // ── Puertas ──────────────────────────────────────────────────

    /// <summary>Answers the next window of an announcement that opens, as the operator would.</summary>
    private static IDisposable WhenQrOpens(Action<QrAnnouncementWindow> act) =>
        Window.WindowOpenedEvent.AddClassHandler<QrAnnouncementWindow>(
            (window, _) => Dispatcher.UIThread.Post(() => act(window)));

    private static void Fill(QrAnnouncementWindow window)
    {
        Of<TextBox>(window, "TitleBox").Text = "Aviso del campamento";
        Of<TextBox>(window, "ContentBox").Text = Link;
        Dispatcher.UIThread.RunJobs();
        Push(window, "AcceptButton");
    }

    private static Button QrDoor(OpenWindow open, string door)
    {
        var songs = SongsOf(open);
        return door == "boton"
            ? songs.FindControl<Button>("SermonsQrButton")!
            : songs.FindControl<StackPanel>("EmptySermons")!.Children.OfType<Button>()
                .Single(b => b.Content as string == "Anuncio con QR");
    }

    [AvaloniaTheory]
    [InlineData("menu")]
    [InlineData("boton")]
    [InlineData("vacia")]
    public void Every_door_makes_a_sermon_with_the_announcement_and_cancel_makes_none(string door)
    {
        LoadSavedQrs();
        using var open = new OpenWindow(songs: door != "vacia", qr: new AvaloniaQrAnnouncementDialog());
        open.Vm.ChooseSermonsTabCommand.Execute(null);
        ScreenBenchTests.Settle();
        void Go()
        {
            if (door == "menu")
            {
                var item = open.Menu.GetLogicalDescendants().OfType<MenuItem>()
                    .Single(m => m.Header as string == "Nuevo anuncio con QR…");
                Assert.Same(open.Vm.NewQrAnnouncementCommand, item.Command);
                item.Command!.Execute(null);
            }
            else
            {
                Click(open, QrDoor(open, door));
            }

            Dispatcher.UIThread.RunJobs();
        }

        var before = open.Vm.Songs.Count;
        var opened = 0;
        using (WhenQrOpens(w => { opened++; Of<TextBox>(w, "ContentBox").Text = Link; w.Close(); }))
            Go();
        Assert.Equal(1, opened);
        Assert.Equal(before, open.Vm.Songs.Count);

        using (WhenQrOpens(Fill))
            Go();

        Assert.Equal(before + 1, open.Vm.Songs.Count);
        Assert.Equal("Aviso del campamento", open.Vm.SelectedSong?.Title);
        var saved = open.Sample.Songs.Get(open.Vm.SelectedSong!.Id)!;
        var box = Assert.Single(Assert.Single(saved.Sections).GetOverride()!.TextBoxes, b => b.Qr);
        Assert.Equal(Link, box.Text);
        Assert.Equal("Anuncio con QR listo. Con clic derecho → «Diseño del sermón…» le cambiás el diseño.",
            open.Vm.StatusText);
    }

    [AvaloniaFact]
    public void The_announcement_on_the_screen_has_a_code_that_reads()
    {
        LoadSavedQrs();
        using var open = new OpenWindow(qr: new AvaloniaQrAnnouncementDialog());
        using (WhenQrOpens(Fill))
            open.Vm.NewQrAnnouncementCommand.Execute(null);
        Dispatcher.UIThread.RunJobs();

        open.Vm.ProjectFirstSlideCommand.Execute(null);
        Dispatcher.UIThread.RunJobs();
        var live = open.Named<ProjectedView>("LiveView").SlideView;

        var screen = new Window { Width = 1280, Height = 720, Content = new SlideView { Slide = live.Slide } };
        screen.Show();
        ScreenBenchTests.Settle();
        QrPixels.Reads(screen, Assert.Single(QrPixels.CodesIn(screen)), Link);
        screen.Close();
    }

    /// <summary>Review of batch 28y: «Nueva diapositiva» of the open sermon, with its undo; cancelled, nothing.</summary>
    [AvaloniaFact]
    public void An_announcement_added_to_the_open_sermon_can_be_undone_and_cancel_adds_none()
    {
        LoadSavedQrs();
        using var open = new OpenWindow(qr: new AvaloniaQrAnnouncementDialog());
        using (WhenQrOpens(Fill))
            open.Vm.NewQrAnnouncementCommand.Execute(null);
        var id = open.Vm.SelectedSong!.Id;
        int Slides() => open.Sample.Songs.Get(id)!.Sections.Count;
        Assert.Equal(1, Slides());

        using (WhenQrOpens(w => w.Close()))
            open.Vm.NewSermonSlide(SermonFormat.QrAnnouncement, open.Vm.Slides[0]);
        Assert.Equal(1, Slides());

        using (WhenQrOpens(Fill))
            open.Vm.NewSermonSlide(SermonFormat.QrAnnouncement, open.Vm.Slides[0]);
        Assert.Equal(2, Slides());

        open.Vm.SlidesOrderLocked = false;
        open.Vm.UndoSongChangeCommand.Execute(null);
        Assert.Equal(1, Slides());
    }
}
