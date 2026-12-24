using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using EcclesiaCast.App.Services;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Songs;

namespace EcclesiaCast.App.Views;

/// <summary>
/// The gallery of looks of a song or a sermon, made like «Plantillas listas»
/// in Temas (asked for on 10/12/2026): every card is the song or the sermon
/// itself drawn with that look, so the choice is made by seeing it. Passing
/// the mouse over a card shows it big; a click chooses it; «Usar» puts it.
/// Under the big preview, a few slides of different kinds (a title, the
/// points, a verse) are drawn with the same look, and a click on one shows it
/// big and on every card.
/// <para>
/// The cards are <see cref="SlideThumbnail"/>s: they draw when the computer is
/// free and without the shadow, so a modest notebook does not stall; only the
/// big preview is a whole <see cref="SlideView"/>.
/// </para>
/// </summary>
public partial class LookGalleryWindow : Window
{
    /// <summary>A card of the gallery.</summary>
    public sealed partial class Card(LookChoice choice, ImageSource? backdrop) : ObservableObject
    {
        public LookChoice Choice { get; } = choice;

        public string Name => Choice.Name;

        public string Group => Choice.Group;

        public bool IsOn => Choice.IsOn;

        /// <summary>The look saved, when another one is on: the way back.</summary>
        public string Note => Choice.IsSaved && !Choice.IsOn ? "Como estaba" : string.Empty;

        public bool HasNote => Note.Length > 0;

        /// <summary>
        /// The song's own background, as on the screen; without one the card
        /// shows the look as it is (a look without background, the checkerboard).
        /// </summary>
        public ImageSource? Backdrop { get; } = backdrop;

        [ObservableProperty]
        private SlideContent? _preview;
    }

    /// <summary>A slide of the song or the sermon under the big preview.</summary>
    public sealed partial class Sample(GallerySlide slide) : ObservableObject
    {
        public GallerySlide Slide { get; } = slide;

        public string Label => Slide.IsExample ? $"{Slide.Label} (ejemplo)" : Slide.Label;

        [ObservableProperty]
        private SlideContent? _preview;

        [ObservableProperty]
        private ImageSource? _backdrop;

        [ObservableProperty]
        private bool _isFocused;
    }

    private readonly LookGalleryRequest _request;

    /// <summary>The cards as offered, less the designs of its own renamed or deleted here.</summary>
    private List<LookChoice> _choices;
    private readonly ObservableCollection<Card> _cards = [];
    private readonly ObservableCollection<Sample> _samples = [];
    private int _focus;
    private Card? _hovered;

    // The shape the cards are drawn in (tanda U), read by their templates.
    public SlideCanvas Shape { get; }

    public double ShapeRatio => Shape.Ratio;

    public double CardWidth => DesignShapes.Fit(Shape, 186, 150).Width;

    public double CardHeight => DesignShapes.Fit(Shape, 186, 150).Height;

    public LookGalleryWindow(LookGalleryRequest request)
    {
        Shape = request.Canvas;
        InitializeComponent();
        BigView.CanvasSource = new OutputCanvas(Shape);
        BigBox.AspectRatio = Shape.Ratio;
        ShapeBar.Show(Shape, canSwitch: false);
        _request = request;
        _choices = request.Choices.ToList();
        Title = request.Title;

        CardsTitle.Text = request.IsSermon ? "DISEÑOS" : "TEMAS Y PLANTILLAS";
        CardsHint.Text = "Pasá el mouse para verlo grande; un clic lo elige y doble clic lo usa.";
        SamplesHint.Text = request.IsSermon
            ? "Otras diapositivas del sermón con el mismo diseño: clic en una para verla grande y en todas las tarjetas."
            : "Otras partes de la canción con el mismo tema: clic en una para verla grande y en todas las tarjetas.";
        RetouchButton.Content = request.IsSermon ? "✏ Retocar el diseño…" : "✏ Retocar letra, colores y fondo…";
        RetouchButton.ToolTip = request.IsSermon
            ? "Pone el diseño elegido y abre el editor del diseño del sermón: el título, los puntos y el versículo, uno por uno"
            : "Pone el elegido y abre el editor de temas sobre el tema de la canción, para cambiar la letra, los colores o el fondo";

        // The big preview shows the song's own background, as the screen does
        // (it covers the theme's colour there); without one, the look as it is.
        BigBackdrop.Source = request.Backdrop as ImageSource;
        BigView.IsOverMedia = request.Backdrop is not null;

        foreach (var slide in request.Slides)
            _samples.Add(new Sample(slide));
        SamplesList.ItemsSource = _samples;
        SamplesHint.Visibility = SamplesList.Visibility = _samples.Count > 1 ? Visibility.Visible : Visibility.Collapsed;

        foreach (var choice in request.Choices)
            _cards.Add(new Card(choice, request.Backdrop as ImageSource));
        var view = CollectionViewSource.GetDefaultView(_cards);
        view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(Card.Group)));
        CardsList.ItemsSource = view;

        _focus = Math.Clamp(request.Focus, 0, Math.Max(0, _samples.Count - 1));
        DrawCards();
        CardsList.SelectedItem = _cards.FirstOrDefault(c => c.IsOn) ?? _cards.FirstOrDefault();
        Loaded += (_, _) =>
        {
            if (CardsList.SelectedItem is not null)
                CardsList.ScrollIntoView(CardsList.SelectedItem);
            (CardsList.ItemContainerGenerator.ContainerFromItem(CardsList.SelectedItem) as ListBoxItem)?.Focus();
        };
    }

    /// <summary>The card chosen, or null when the window was closed without choosing.</summary>
    public LookGalleryAnswer? Answer { get; private set; }

    private Card? Chosen => CardsList.SelectedItem as Card;

    /// <summary>What the big preview shows: the card under the mouse, or else the one chosen.</summary>
    private Card? Shown => _hovered ?? Chosen;

    // ── Dibujo ───────────────────────────────────────────────────

    /// <summary>Every card with the slide in focus (they draw when the computer is free).</summary>
    private void DrawCards()
    {
        if (_samples.Count == 0)
            return;
        var slide = _samples[_focus].Slide;
        foreach (var card in _cards)
            card.Preview = slide.For(card.Choice);
        for (var i = 0; i < _samples.Count; i++)
            _samples[i].IsFocused = i == _focus;
    }

    /// <summary>The big preview, the slides under it and what is written about the look shown.</summary>
    private void ShowLook()
    {
        if (Shown is not { } card)
            return;

        foreach (var sample in _samples)
        {
            sample.Preview = sample.Slide.For(card.Choice);
            sample.Backdrop = card.Backdrop;
        }

        BigView.Slide = _samples.Count > 0 ? _samples[_focus].Preview : null;
        ShownName.Text = card.Name;
        ShownDescription.Text = card.Choice.Description;
        ShownOnBadge.Visibility = card.IsOn ? Visibility.Visible : Visibility.Collapsed;
        ShownHovering.Visibility = _hovered is not null && _hovered != Chosen ? Visibility.Visible : Visibility.Collapsed;
        OwnDesignButtons.Visibility = _hovered is null && card.Choice.Kind == LookKind.OwnDesign
                                      && OwnSermonDesignSettings.Current is not null
            ? Visibility.Visible
            : Visibility.Collapsed;
    }

    /// <summary>The button and the note at the bottom, for the card chosen.</summary>
    private void UpdateApply()
    {
        if (Chosen is not { } card)
        {
            ApplyButton.IsEnabled = RetouchButton.IsEnabled = false;
            return;
        }

        var putNow = card.IsOn && !ChangedHere(card);
        ApplyButton.IsEnabled = !putNow;
        RetouchButton.IsEnabled = true;
        ApplyButton.Content = putNow ? "Ya está puesto" : $"Usar «{card.Name}»";
        ApplyNote.Text = putNow
            ? "Es el que tiene ahora. Elegí otro a la derecha, o «Retocar» para cambiar la letra, los colores o el fondo."
            : _request.InEditor
                ? "Se ve enseguida en el editor y queda al tocar «Guardar»."
                : WhatHappens(card.Choice);
    }

    private string WhatHappens(LookChoice choice) => choice.Kind switch
    {
        LookKind.MainTheme => "La canción vuelve a seguir el tema principal.",
        LookKind.SharedTheme => "La canción usa ese tema y sigue sus cambios.",
        LookKind.Preset => "Pasa a ser el tema propio de la canción; el tema principal no cambia.",
        LookKind.Design or LookKind.OwnDesign => "Se guarda enseguida: cambian los colores y la letra, lo escrito no se toca.",
        _ => "Vuelve a como estaba.",
    };

    // ── Eventos ──────────────────────────────────────────────────

    private void CardsList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        _hovered = null;
        ShowLook();
        UpdateApply();
    }

    private void Card_MouseEnter(object sender, MouseEventArgs e)
    {
        if (sender is not ListBoxItem { DataContext: Card card } || card == _hovered)
            return;
        _hovered = card == Chosen ? null : card;
        ShowLook();
    }

    private void CardsList_MouseLeave(object sender, MouseEventArgs e)
    {
        if (_hovered is null)
            return;
        _hovered = null;
        ShowLook();
    }

    private void Card_DoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (sender is ListBoxItem { DataContext: Card card } && (!card.IsOn || ChangedHere(card)))
            Finish(card, retouch: false);
    }

    private void Sample_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: Sample sample })
            return;
        _focus = _samples.IndexOf(sample);
        DrawCards();
        ShowLook();
    }

    private void Apply_Click(object sender, RoutedEventArgs e)
    {
        if (Chosen is { } card && (!card.IsOn || ChangedHere(card)))
            Finish(card, retouch: false);
    }

    private void Retouch_Click(object sender, RoutedEventArgs e)
    {
        if (Chosen is { } card)
            Finish(card, retouch: true);
    }

    private void Finish(Card card, bool retouch)
    {
        Answer = new LookGalleryAnswer(card.Choice, retouch);
        DialogResult = true;
    }

    // ── «Sin fondo» ──────────────────────────────────────────────

    /// <summary>
    /// «Sin fondo» (asked for on 10/12/2026): every card without its
    /// background, to go over the camera or a video. The card chosen stays
    /// chosen.
    /// </summary>
    private void WithoutBackground_Changed(object sender, RoutedEventArgs e)
    {
        if (!IsInitialized || _cards.Count == 0)
            return;

        var chosen = Chosen is { } card ? _cards.IndexOf(card) : -1;
        var looks = LookChoices.WithoutBackground(_choices, WithoutBackgroundCheck.IsChecked == true);
        _hovered = null;
        for (var i = 0; i < _cards.Count && i < looks.Count; i++)
            _cards[i] = new Card(looks[i], _request.Backdrop as ImageSource);
        DrawCards();
        CardsList.SelectedItem = chosen >= 0 && chosen < _cards.Count ? _cards[chosen] : _cards.FirstOrDefault(c => c.IsOn);
        ShowLook();
        UpdateApply();
    }

    /// <summary>The card was changed here («Sin fondo»): it is not what is on, even if it is that card.</summary>
    private bool ChangedHere(Card card) => !_choices.Contains(card.Choice);

    // ── Diseños propios (tanda M) ────────────────────────────────

    private void RenameOwn_Click(object sender, RoutedEventArgs e)
    {
        if (Chosen is not { Choice: { Kind: LookKind.OwnDesign } choice } card
            || OwnSermonDesignSettings.Current is not { } store)
            return;

        var prompt = new TextPromptWindow("Renombrar el diseño", "Nombre nuevo del diseño:", choice.Name) { Owner = this };
        if (prompt.ShowDialog() != true || string.IsNullOrWhiteSpace(prompt.Value) || prompt.Value == choice.Name)
            return;
        if (!store.Rename(choice.Name, prompt.Value))
        {
            MessageBox.Show(this, $"Ya tenés un diseño que se llama «{prompt.Value}». Elegí otro nombre.",
                "Renombrar el diseño", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        Swap(card, Renamed(choice, prompt.Value.Trim()));
    }

    private void DeleteOwn_Click(object sender, RoutedEventArgs e)
    {
        if (Chosen is not { Choice: { Kind: LookKind.OwnDesign } choice } card
            || OwnSermonDesignSettings.Current is not { } store)
            return;

        var reply = MessageBox.Show(this,
            $"¿Borrar el diseño «{choice.Name}» de la galería?\n\nLos sermones que ya lo tienen puesto lo conservan.",
            "Borrar el diseño", MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (reply != MessageBoxResult.Yes || !store.Delete(choice.Name))
            return;
        Swap(card, null);
    }

    /// <summary>A card of a design of its own with its new name (the look it puts, too, unless it is the one saved).</summary>
    private static LookChoice Renamed(LookChoice choice, string name)
    {
        var design = choice.Design! with { Name = name };
        return choice with
        {
            Name = name,
            Design = design,
            Theme = choice.IsSaved ? choice.Theme : design.ApplyTo(choice.Theme),
        };
    }

    /// <summary>A card renamed (or taken away, with null), here and in what «Sin fondo» starts from.</summary>
    private void Swap(Card card, LookChoice? now)
    {
        var at = _cards.IndexOf(card);
        var original = _choices.FindIndex(c => c.SameAs(card.Choice));
        if (now is null)
        {
            if (original >= 0)
                _choices.RemoveAt(original);
            _cards.RemoveAt(at);
            CardsList.SelectedItem = _cards.FirstOrDefault(c => c.IsOn) ?? _cards.FirstOrDefault();
        }
        else
        {
            if (original >= 0)
            {
                // The card comes from the list again, so it is still «the same» as the one offered.
                _choices[original] = Renamed(_choices[original], now.Name);
                now = LookChoices.WithoutBackground([_choices[original]], WithoutBackgroundCheck.IsChecked == true)[0];
            }

            _cards[at] = new Card(now, _request.Backdrop as ImageSource) { Preview = card.Preview };
            CardsList.SelectedItem = _cards[at];
        }

        ShowLook();
        UpdateApply();
    }
}
