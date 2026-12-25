using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Desktop.Controls;
using EcclesiaCast.Desktop.Services;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.Strings;
using EcclesiaCast.Presentation.ViewModels;
using Serilog;

namespace EcclesiaCast.Desktop.Views;

/// <summary>
/// Pictures and shapes on a slide, the shadow and stroke of them and of cards
/// and codes, and the arrangements saved to use again (WPF's
/// SongDesignerWindow.Elements.cs).
/// </summary>
public sealed partial class SongDesignerWindow
{
    /// <summary>The card a box starts with: black that lets the background through.</summary>
    private static readonly Color DefaultCard = Color.FromArgb(0xB3, 0, 0, 0);

    /// <summary>«🖼 Imagen…»: the file chosen, or null (the tests answer it).</summary>
    internal Func<string?> AskImage { get; set; } =
        () => new AvaloniaDialogs().OpenFile(SongDesignerViewModel.ImageRequest);

    /// <summary>The name of a new design, or null when it was cancelled (the tests answer it).</summary>
    internal Func<string?> AskLayoutName { get; set; } = () =>
    {
        var prompt = new TextPromptWindow(
            Textos.DisenoCancion_Disenos_Guardar, Textos.DisenoCancion_Disenos_Nombre, Textos.DisenoCancion_Disenos_NombreInicial);
        Modal.Run(prompt);
        return prompt.Accepted ? prompt.Value : null;
    };

    private void SetUpElements()
    {
        Closed += (_, _) => DropUnusedPictures();
        foreach (var slider in new[]
                 {
                     OpacitySlider, CornerSlider, ThicknessSlider, CardOpacitySlider,
                     ShadowStrengthSlider, ShadowDistanceSlider, ShadowBlurSlider, BorderWidthSlider,
                 })
            slider.ValueChanged += (_, _) => ElementChanged();
        foreach (var check in new[] { BehindCheck, CardCheck, ElementShadowCheck, BorderCheck })
            check.IsCheckedChanged += (_, _) => ElementChanged();
        foreach (var box in new[] { ShapeColorBox, CardColorBox, BorderColorBox })
        {
            // As the colour of the letter: the text property changes on the spot.
            box.PropertyChanged += (_, e) =>
            {
                if (e.Property == TextBox.TextProperty)
                    ElementChanged();
            };
            box.LostFocus += (_, _) => DropHalfTypedColor(box);
        }
    }

    // ── Agregar ──────────────────────────────────────────────────

    private void AddImage_Click(object? sender, RoutedEventArgs e)
    {
        if (Selected < 0 || AskImage() is not { } path)
            return;

        try
        {
            // Looked at where it is: one that is no use is never copied, nor read whole.
            if (!ThumbnailDecor.CanRead(path, out var partial))
            {
                Notice.Show(Textos.DisenoCancion_Imagen_NoSeLee, Textos.DisenoCancion_Imagen_NoSePudo, NoticeKind.Error);
                return;
            }

            // Some phones and programs write whole pictures that look cut: the operator decides.
            if ((partial || !SlideImages.IsWhole(path))
                && !Notice.Confirm(Textos.DisenoCancion_Imagen_Incompleta, Textos.DisenoCancion_Imagen_AgregarIgual,
                    Textos.Qr_Ventana_Cancelar))
                return;

            var name = SlideImages.Import(path, SlideImages.Folder, out var added);
            if (added)
                _brought.Add(name);
            if (ThumbnailDecor.Picture(name) is not { } picture)
            {
                DropUnusedPictures();
                Notice.Show(Textos.DisenoCancion_Imagen_NoSeLee, Textos.DisenoCancion_Imagen_NoSePudo, NoticeKind.Error);
                return;
            }

            AddElement(SlideElement.Picture(name, picture.PixelSize.Width, picture.PixelSize.Height));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            Log.Error(ex, "The picture could not be copied: {Path}", path);
            Notice.Show(ex.Message, Textos.DisenoCancion_Imagen_NoSePudo, NoticeKind.Error);
        }
    }

    /// <summary>The pictures this window copied into the folder, which nothing had used before.</summary>
    private readonly HashSet<string> _brought = [];

    /// <summary>Whether a song or a sermon of the library has a picture; asked before taking it out of the folder. Not told, it is taken to be used: nothing is deleted.</summary>
    public Func<string, bool> PictureInUse { get; init; } = _ => true;

    /// <summary>
    /// A picture brought here and not kept (the window was cancelled, or it was
    /// taken off again) would travel in every backup. Only the copies this very
    /// window made go, and never one a slide kept, a saved design or another
    /// song uses: the folder may have lost the picture of another song, and
    /// adding it here brought it back.
    /// </summary>
    private void DropUnusedPictures()
    {
        if (_brought.Count == 0)
            return;

        try
        {
            var used = (OwnSlideLayoutSettings.Current?.All ?? [])
                .SelectMany(l => l.Look.FreeElements).Select(e => e.Image).Concat(_vm.PicturesKept()).ToHashSet();
            if (_vm.Saved || IsVisible)
                used.UnionWith(_vm.PicturesInUse());
            var left = _brought.Where(n => !used.Contains(n) && !PictureInUse(n)).ToList();
            foreach (var name in left)
                ThumbnailDecor.Forget(name);
            SlideImages.DropUnused(left, [], SlideImages.Folder);
            _brought.ExceptWith(left);
        }
        catch (Exception ex)
        {
            // Not known whether they are used: they stay, and closing goes on.
            Log.Warning(ex, "A picture not used could not be deleted");
        }
    }

    private void AddShape_Click(object? sender, RoutedEventArgs e) => MainWindow.OpenRows(AddShapeButton, ShapeRows());

    /// <summary>The rows of «◼ Figura ▾».</summary>
    internal IReadOnlyList<MenuRow> ShapeRows() =>
        [.. SongDesignerViewModel.Shapes.Select(kind => new MenuRow(
            MenuRowKind.Item, SongDesignerViewModel.KindName(kind), Click: () => AddElement(SlideElement.Fresh(kind))))];

    private void AddElement(SlideElement element)
    {
        if (Selected < 0)
            return;

        if (_editing)
            CommitEdit();
        CommitPendingFont();

        _vm.AddElement(Selected, element);
        ShowBoxes();
        ElementSectionPill.IsChecked = true;
    }

    private void TurnLine_Click(object? sender, RoutedEventArgs e)
    {
        if (!_vm.TurnLine(Selected))
            return;

        PlaceBox(_vm.OverrideOf(Selected)!);
        RefreshSelected();
    }

    /// <summary>Puts the chosen element on every other slide that does not have it already.</summary>
    private void RepeatElement_Click(object? sender, RoutedEventArgs e)
    {
        if (_vm.ChosenElement(Selected) is not { } element)
            return;

        var added = _vm.RepeatElement(Selected);
        for (var i = 0; i < _thumbs.Count; i++)
            _thumbs[i].Slide = _vm.BuildSlide(i);

        Notice.Show(
            added == 0
                ? Textos.DisenoCancion_Elemento_YaLoTenian
                : string.Format(Textos.DisenoCancion_Elemento_SePusoEn, added),
            SongDesignerViewModel.KindName(element.Kind));
    }

    // ── La sección «Elemento» ────────────────────────────────────

    /// <summary>
    /// Fills the «Elemento» section for what is chosen. True when it is a
    /// picture or a shape: there is no lettering to load then.
    /// </summary>
    private bool LoadElementPanel()
    {
        var panel = _vm.ElementPanel(Selected);

        ElementSectionPill.IsVisible = panel is not null;
        TextSectionPill.IsEnabled = panel?.IsElement != true;
        if (panel is null && ElementSectionPill.IsChecked == true)
            TextSectionPill.IsChecked = true;
        if (panel?.IsElement == true && TextSectionPill.IsChecked == true)
            ElementSectionPill.IsChecked = true;

        var element = panel?.IsElement == true;
        ShapeColorPanel.IsVisible = element && panel!.Kind != ElementKind.Image;
        OpacityPanel.IsVisible = element;
        CornerPanel.IsVisible = panel?.Kind == ElementKind.Rounded;
        ThicknessPanel.IsVisible = panel?.Kind == ElementKind.Line;
        LayerPanel.IsVisible = element;
        CardPanel.IsVisible = panel is { IsElement: false, IsQr: false };
        CardHint.IsVisible = CardPanel.IsVisible;

        if (panel is null)
            return false;

        ElementShadowCheck.IsChecked = panel.HasShadow;
        ShadowStrengthSlider.Value = panel.ShadowPercent;
        ShadowDistanceSlider.Value = panel.ShadowDistance;
        ShadowBlurSlider.Value = panel.ShadowBlur;
        BorderCheck.IsChecked = panel.HasBorder;
        BorderWidthSlider.Value = panel.BorderWidth;
        BorderColorBox.Text = panel.BorderColor;

        if (element)
        {
            ShapeColorBox.Text = panel.Color;
            OpacitySlider.Value = panel.OpacityPercent;
            CornerSlider.Value = panel.Corner;
            ThicknessSlider.Value = panel.Thickness;
            BehindCheck.IsChecked = panel.Behind;
        }
        else
        {
            CardCheck.IsChecked = ColorOf(panel.CardFill) is not null;
            var card = ColorOf(panel.CardFill) ?? DefaultCard;
            CardColorBox.Text = CardText(card);
            CardOpacitySlider.Value = card.A / 255.0 * 100;
        }

        UpdateElementSwatches();
        return element;
    }

    private static string CardText(Color card) => $"#{card.R:X2}{card.G:X2}{card.B:X2}";

    /// <summary>Whatever is touched in the section is written to what is chosen.</summary>
    private void ElementChanged()
    {
        if (_loading || Selected < 0)
            return;

        var card = ColorOf(CardColorBox.Text);
        var applied = _vm.ApplyElement(Selected, new SlideElementForm(
            Typed(ShapeColorBox),
            OpacitySlider.Value,
            CornerSlider.Value,
            ThicknessSlider.Value,
            BehindCheck.IsChecked == true,
            CardCheck.IsChecked == true,
            card is { } rgb
                ? $"#{(byte)Math.Round(CardOpacitySlider.Value * 2.55):X2}{rgb.R:X2}{rgb.G:X2}{rgb.B:X2}"
                : null,
            ElementShadowCheck.IsChecked == true,
            ShadowStrengthSlider.Value,
            ShadowDistanceSlider.Value,
            ShadowBlurSlider.Value,
            BorderCheck.IsChecked == true,
            BorderWidthSlider.Value,
            Typed(BorderColorBox)));
        if (!applied)
            return;

        UpdateElementSwatches();
        RefreshSelected();
    }

    /// <summary>The colour written in the box; null while it is half typed.</summary>
    private static string? Typed(TextBox box) => ColorOf(box.Text) is null ? null : box.Text!.Trim();

    /// <summary>
    /// A colour of «#RRGGBB», «#AARRGGBB» or a name. Avalonia reads «rgb(…)»
    /// too, and the program for Windows would find no colour there.
    /// </summary>
    private static Color? ColorOf(string? text) =>
        text?.Contains('(') != true && ThumbnailDecor.Brush(text) is SolidColorBrush brush ? brush.Color : null;

    /// <summary>A colour left half typed was never kept: the box shows again the one there is.</summary>
    private void DropHalfTypedColor(TextBox box)
    {
        if (ColorOf(box.Text) is not null || _vm.ElementPanel(Selected) is not { } panel)
            return;

        _loading = true;
        box.Text = ReferenceEquals(box, ShapeColorBox) ? panel.Color
            : ReferenceEquals(box, BorderColorBox) ? panel.BorderColor
            : CardText(ColorOf(panel.CardFill) ?? DefaultCard);
        UpdateElementSwatches();
        _loading = false;
    }

    private void UpdateElementSwatches()
    {
        ShapeSwatch.Background = SwatchOf(ShapeColorBox);
        CardSwatch.Background = SwatchOf(CardColorBox);
        BorderSwatch.Background = SwatchOf(BorderColorBox);

        static IBrush? SwatchOf(TextBox box) => ColorOf(box.Text) is { } color ? new SolidColorBrush(color) : null;
    }

    private void PickInto(TextBox box)
    {
        if (_vm.PickColor(box.Text?.Trim() ?? string.Empty) is { } picked)
            box.Text = picked;
    }

    private void PickShapeColor_Click(object? sender, RoutedEventArgs e) => PickInto(ShapeColorBox);

    private void PickCardColor_Click(object? sender, RoutedEventArgs e) => PickInto(CardColorBox);

    private void PickBorderColor_Click(object? sender, RoutedEventArgs e) => PickInto(BorderColorBox);

    // ── Diseños propios de diapositiva ───────────────────────────

    private void SaveLayout_Click(object? sender, RoutedEventArgs e)
    {
        if (Selected < 0 || OwnSlideLayoutSettings.Current is null)
            return;

        if (_editing)
            CommitEdit();
        CommitPendingFont();

        if (AskLayoutName() is not { } name)
            return;
        name = SongDesignerViewModel.LayoutName(name);

        // Closing the question keeps nothing, as the sermon's designs.
        if (_vm.SaveLayout(Selected, name, () => Notice.Choose(string.Format(Textos.DisenoCancion_Disenos_YaHay, name),
                Textos.DisenoCancion_Disenos_Reemplazarlo, Textos.DisenoCancion_Disenos_LosDos,
                Textos.Qr_Ventana_Cancelar, Textos.DisenoCancion_Disenos_Guardar)) is { } saved)
            Notice.Show(string.Format(Textos.DisenoCancion_Disenos_Quedo, saved.Name), Textos.DisenoCancion_Disenos_Guardado);
    }

    private void Layouts_Click(object? sender, RoutedEventArgs e) => MainWindow.OpenRows(LayoutsButton, LayoutRows());

    /// <summary>The rows of «Mis diseños ▾».</summary>
    internal IReadOnlyList<MenuRow> LayoutRows() => SongDesignerViewModel.LayoutMenu(ApplyLayout, DeleteLayout);

    private static void DeleteLayout(SlideLayout layout)
    {
        if (Notice.Confirm(string.Format(Textos.DisenoCancion_Disenos_BorrarPregunta, layout.Name),
                Textos.DisenoCancion_Disenos_BorrarSi, Textos.Qr_Ventana_Cancelar))
            OwnSlideLayoutSettings.Current?.Delete(layout.Name);
    }

    private void ApplyLayout(SlideLayout layout)
    {
        if (Selected < 0)
            return;

        if (_editing)
            CommitEdit();

        // The editor has no way back: what the slide would lose is asked first.
        if (_vm.LayoutTakesElements(Selected, layout)
            && !Notice.Confirm(string.Format(Textos.DisenoCancion_Disenos_PonerPregunta, layout.Name),
                Textos.DisenoCancion_Disenos_PonerSi, Textos.Qr_Ventana_Cancelar, destructive: true))
            return;

        _vm.ApplyLayout(Selected, layout);
        ShowBoxes();
    }
}
