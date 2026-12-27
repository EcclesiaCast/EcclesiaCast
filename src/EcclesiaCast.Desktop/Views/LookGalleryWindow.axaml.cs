using System.Collections.ObjectModel;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.Strings;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Views;

/// <summary>A row of the gallery: a card, or the heading of a group of cards (WPF groups them with GroupStyle).</summary>
public sealed class LookGalleryCard : ObservableObject
{
    private SlideContent? _preview;

    private LookGalleryCard(string header, LookChoice? choice, IImage? backdrop)
    {
        Header = header;
        Choice = choice;
        Backdrop = backdrop;
    }

    public static LookGalleryCard HeaderOf(string group) => new(group, null, null);

    public static LookGalleryCard Of(LookChoice choice, IImage? backdrop) => new(string.Empty, choice, backdrop);

    public string Header { get; }

    public LookChoice? Choice { get; }

    public bool IsCard => Choice is not null;

    public string Name => Choice?.Name ?? Header;

    public string? Description => Choice?.Description;

    public bool IsOn => Choice?.IsOn == true;

    /// <summary>The look saved, when another one is on: the way back.</summary>
    public string Note => Choice is null ? string.Empty : LookGalleryModel.NoteOf(Choice);

    public bool HasNote => Note.Length > 0;

    /// <summary>The song's own background, as on the screen; without one the card shows the look as it is.</summary>
    public IImage? Backdrop { get; }

    public SlideContent? Preview
    {
        get => _preview;
        set => SetProperty(ref _preview, value);
    }
}

/// <summary>A slide of the song or the sermon under the big preview.</summary>
public sealed class LookGallerySample(GallerySlide slide) : ObservableObject
{
    private SlideContent? _preview;
    private IImage? _backdrop;
    private bool _isFocused;

    public GallerySlide Slide { get; } = slide;

    public string Label => LookGalleryModel.SampleLabel(Slide);

    public SlideContent? Preview
    {
        get => _preview;
        set => SetProperty(ref _preview, value);
    }

    public IImage? Backdrop
    {
        get => _backdrop;
        set => SetProperty(ref _backdrop, value);
    }

    public bool IsFocused
    {
        get => _isFocused;
        set => SetProperty(ref _isFocused, value);
    }
}

/// <summary>
/// The gallery of looks of a song or a sermon (tanda 28n, WPF's
/// LookGalleryWindow): every card is the song or the sermon itself drawn with
/// that look. Passing the mouse over a card shows it big; a click chooses it;
/// «Usar» puts it. What it decides is in <see cref="LookGalleryModel"/>.
/// </summary>
public sealed partial class LookGalleryWindow : Window
{
    private readonly LookGalleryModel _model;
    private readonly IImage? _backdrop;
    private readonly ObservableCollection<LookGalleryCard> _cards = [];
    private readonly ObservableCollection<LookGallerySample> _samples = [];
    private readonly Func<string, string, string, string?> _ask;
    private readonly Func<string, string, bool> _confirm;
    private LookGalleryCard? _hovered;

    /// <summary>The shape the cards are drawn in (tanda U), read by their templates.</summary>
    public SlideCanvas Shape { get; }

    public double ShapeRatio => Shape.Ratio;

    public double CardWidth => DesignShapes.Fit(Shape, 186, 150).Width;

    public double CardHeight => DesignShapes.Fit(Shape, 186, 150).Height;

    /// <summary>The window as the previewer makes it: no cards.</summary>
    public LookGalleryWindow() : this(new LookGalleryRequest
    {
        Title = string.Empty, Choices = [], Slides = [], Canvas = SlideCanvas.Design,
    })
    {
    }

    /// <param name="ask">Asks a text (title, message, start); null when cancelled. By default, the window of a short text.</param>
    /// <param name="confirm">Asks before deleting (message, title). By default, a notice with «Borrar».</param>
    public LookGalleryWindow(LookGalleryRequest request,
        Func<string, string, string, string?>? ask = null, Func<string, string, bool>? confirm = null)
    {
        Shape = request.Canvas;
        InitializeComponent();
        BigView.CanvasSource = new OutputCanvas(Shape);
        BigBox.AspectRatio = Shape.Ratio;
        ShapeBar.Show(Shape, canSwitch: false);
        _model = new LookGalleryModel(request);
        _backdrop = request.Backdrop as IImage;
        _ask = ask ?? AskText;
        _confirm = confirm ?? ((message, title) => Notice.Confirm(message, Textos.Galeria_Borrar, Textos.Galeria_Cancelar, title,
            destructive: true));
        if (!string.IsNullOrEmpty(request.Title))
            Title = request.Title;

        CardsTitle.Text = _model.CardsTitle;
        CardsHint.Text = _model.CardsHint;
        SamplesHint.Text = _model.SamplesHint;
        RetouchText.Text = _model.RetouchText;
        Avalonia.Automation.AutomationProperties.SetName(RetouchButton, _model.RetouchText);
        ToolTip.SetTip(RetouchButton, _model.RetouchHelp);

        // The big preview shows the song's own background, as the screen does.
        BigBackdrop.Source = _backdrop;
        BigView.IsOverMedia = _backdrop is not null;

        foreach (var slide in request.Slides)
            _samples.Add(new LookGallerySample(slide));
        SamplesList.ItemsSource = _samples;
        SamplesHint.IsVisible = SamplesList.IsVisible = _model.ShowsSamples;

        CardsList.ItemsSource = _cards;
        FillCards();
        DrawCards();

        CardsList.SelectionChanged += (_, _) => CardsChanged();
        CardsList.ContainerPrepared += (_, e) =>
        {
            e.Container.PointerEntered += (_, _) => CardEntered(e.Container.DataContext as LookGalleryCard);
            e.Container.DoubleTapped += (_, _) => CardDoubleTapped(e.Container.DataContext as LookGalleryCard);
        };
        CardsList.PointerExited += (_, _) => CardsLeft();
        CardsList.AddHandler(KeyDownEvent, CardsKeyDown, RoutingStrategies.Tunnel);
        WithoutBackgroundCheck.IsCheckedChanged += (_, _) => WithoutBackgroundChanged();

        CardsList.SelectedItem = CardOf(_model.FirstChosen);
        CardsChanged();
        Opened += (_, _) =>
        {
            if (CardsList.SelectedItem is { } chosen)
            {
                CardsList.ScrollIntoView(chosen);
                (CardsList.ContainerFromItem(chosen) as ListBoxItem)?.Focus();
            }
        };
    }

    /// <summary>The card chosen, or null when the window was closed without choosing.</summary>
    public LookGalleryAnswer? Answer { get; private set; }

    public LookGalleryModel Model => _model;

    private LookGalleryCard? Chosen => CardsList.SelectedItem as LookGalleryCard;

    /// <summary>What the big preview shows: the card under the mouse, or else the one chosen.</summary>
    private LookGalleryCard? Shown => _hovered ?? Chosen;

    private LookGalleryCard? CardOf(LookChoice? choice) =>
        choice is null ? null : _cards.FirstOrDefault(c => ReferenceEquals(c.Choice, choice));

    /// <summary>The rows of the list: each heading with its cards, in the order of the model.</summary>
    private void FillCards()
    {
        var previews = _cards.Where(c => c.Choice is not null).ToDictionary(c => c.Choice!, c => c.Preview);
        _cards.Clear();
        foreach (var (group, indexes) in _model.Groups())
        {
            _cards.Add(LookGalleryCard.HeaderOf(group));
            foreach (var i in indexes)
            {
                var choice = _model.Cards[i];
                var card = LookGalleryCard.Of(choice, _backdrop);
                card.Preview = previews.GetValueOrDefault(choice);
                _cards.Add(card);
            }
        }
    }

    // ── Dibujo ───────────────────────────────────────────────────

    /// <summary>Every card with the slide in focus.</summary>
    private void DrawCards()
    {
        foreach (var card in _cards.Where(c => c.Choice is not null))
            card.Preview = _model.Preview(card.Choice!);
        for (var i = 0; i < _samples.Count; i++)
            _samples[i].IsFocused = i == _model.Focus;
    }

    /// <summary>The big preview, the slides under it and what is written about the look shown.</summary>
    private void ShowLook()
    {
        var card = Shown;
        if (card?.Choice is not { } choice)
            return;

        foreach (var sample in _samples)
        {
            sample.Preview = sample.Slide.For(choice);
            sample.Backdrop = card.Backdrop;
        }

        BigView.Slide = _samples.Count > 0 ? _samples[_model.Focus].Preview : null;
        ShownName.Text = FactoryNames.Look(choice);
        ShownDescription.Text = FactoryNames.LookDescription(choice);
        ShownOnBadge.IsVisible = card.IsOn;
        ShownHovering.IsVisible = _hovered is not null && _hovered != Chosen;
        OwnDesignButtons.IsVisible = LookGalleryModel.ShowsOwnButtons(choice, _hovered is not null);
    }

    /// <summary>The button and the note at the bottom, for the card chosen.</summary>
    private void UpdateApply()
    {
        if (Chosen is not { Choice: { } choice })
        {
            ApplyButton.IsEnabled = RetouchButton.IsEnabled = false;
            return;
        }

        var apply = _model.Apply(choice);
        ApplyButton.IsEnabled = apply.CanUse;
        RetouchButton.IsEnabled = true;
        ApplyText.Text = apply.Text;
        Avalonia.Automation.AutomationProperties.SetName(ApplyButton, apply.Text);
        ApplyNote.Text = apply.Note;
    }

    // ── Eventos ──────────────────────────────────────────────────

    private void CardsChanged()
    {
        _hovered = null;
        ShowLook();
        UpdateApply();
    }

    private void CardEntered(LookGalleryCard? card)
    {
        if (card is not { IsCard: true } || card == _hovered)
            return;
        _hovered = card == Chosen ? null : card;
        ShowLook();
    }

    private void CardsLeft()
    {
        if (_hovered is null)
            return;
        _hovered = null;
        ShowLook();
    }

    /// <summary>
    /// Home, End, ↑ and ↓ over the headings. WPF's GroupStyle lets them cross
    /// from one group to the next; here a heading is a row that cannot be
    /// chosen, and the list stopped at it (↓ stayed in the first group, Home
    /// did nothing). They go to the first or the last card, or to the nearest
    /// card of the row above or below. ← and → already skip the headings.
    /// </summary>
    private void CardsKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyModifiers != KeyModifiers.None || e.Key is not (Key.Home or Key.End or Key.Up or Key.Down))
            return;
        var cards = _cards.Where(c => c.IsCard).ToList();
        if (cards.Count == 0)
            return;

        e.Handled = true;
        var target = e.Key switch
        {
            Key.Home => cards[0],
            Key.End => cards[^1],
            _ => NearestCard(above: e.Key == Key.Up),
        };
        if (target is null)
            return;
        CardsList.SelectedItem = target;
        CardsList.ScrollIntoView(target);
        (CardsList.ContainerFromItem(target) as ListBoxItem)?.Focus();
    }

    /// <summary>The card of the row above or below the one chosen, the nearest to it from side to side.</summary>
    private LookGalleryCard? NearestCard(bool above)
    {
        if (Chosen is not { } chosen || CardsList.ContainerFromItem(chosen) is not { } from)
            return null;

        var here = from.Bounds;
        var rows = _cards
            .Where(c => c.IsCard)
            .Select(c => (Card: c, Box: CardsList.ContainerFromItem(c)?.Bounds))
            .Where(x => x.Box is { } b && (above ? b.Bottom <= here.Top + 1 : b.Top >= here.Bottom - 1))
            .Select(x => (x.Card, Box: x.Box!.Value))
            .ToList();
        if (rows.Count == 0)
            return null;

        var row = above ? rows.Max(x => x.Box.Top) : rows.Min(x => x.Box.Top);
        return rows.Where(x => Math.Abs(x.Box.Top - row) < 1)
            .MinBy(x => Math.Abs(x.Box.Center.X - here.Center.X)).Card;
    }

    private void CardDoubleTapped(LookGalleryCard? card)
    {
        if (card is { Choice: { } choice } && _model.CanUse(choice))
            Finish(choice, retouch: false);
    }

    private void Sample_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is not Control { DataContext: LookGallerySample sample })
            return;
        _model.Focus = _samples.IndexOf(sample);
        DrawCards();
        ShowLook();
    }

    private void Apply_Click(object? sender, RoutedEventArgs e)
    {
        if (Chosen is { Choice: { } choice } && _model.CanUse(choice))
            Finish(choice, retouch: false);
    }

    private void Retouch_Click(object? sender, RoutedEventArgs e)
    {
        if (Chosen is { Choice: { } choice })
            Finish(choice, retouch: true);
    }

    private void Cancel_Click(object? sender, RoutedEventArgs e) => Close();

    private void Finish(LookChoice choice, bool retouch)
    {
        Answer = new LookGalleryAnswer(choice, retouch);
        Close();
    }

    // ── «Sin fondo» ──────────────────────────────────────────────

    /// <summary>«Sin fondo»: every card without its background. The card chosen stays chosen.</summary>
    private void WithoutBackgroundChanged()
    {
        if (_model.Cards.Count == 0)
            return;

        var chosen = Chosen?.Choice is { } c ? _model.Cards.IndexOf(c) : -1;
        _model.SetWithoutBackground(WithoutBackgroundCheck.IsChecked == true);
        _hovered = null;
        FillCards();
        DrawCards();
        CardsList.SelectedItem = chosen >= 0 && chosen < _model.Cards.Count
            ? CardOf(_model.Cards[chosen])
            : CardOf(_model.Cards.FirstOrDefault(x => x.IsOn));
        ShowLook();
        UpdateApply();
    }

    // ── Diseños propios (tanda M) ────────────────────────────────

    private void RenameOwn_Click(object? sender, RoutedEventArgs e)
    {
        if (Chosen is not { Choice: { Kind: LookKind.OwnDesign } choice })
            return;

        var name = _ask(Textos.Galeria_RenombrarTitulo, Textos.Galeria_NombreNuevo, choice.Name);
        if (_model.Rename(choice, name, out var taken) is not { } renamed)
        {
            if (taken)
                Notice.Show(string.Format(Textos.Galeria_NombreTomado, name), Textos.Galeria_RenombrarTitulo);
            return;
        }

        FillCards();
        DrawCards();
        CardsList.SelectedItem = CardOf(renamed);
        ShowLook();
        UpdateApply();
    }

    private void DeleteOwn_Click(object? sender, RoutedEventArgs e)
    {
        if (Chosen is not { Choice: { Kind: LookKind.OwnDesign } choice })
            return;

        if (!_confirm(LookGalleryModel.DeleteQuestion(choice), Textos.Galeria_BorrarTitulo) || !_model.Delete(choice))
            return;

        FillCards();
        DrawCards();
        CardsList.SelectedItem = CardOf(_model.FirstChosen);
        ShowLook();
        UpdateApply();
    }

    private static string? AskText(string title, string message, string start)
    {
        var prompt = new TextPromptWindow(title, message, start);
        Modal.Run(prompt);
        return prompt.Accepted ? prompt.Value : null;
    }
}
