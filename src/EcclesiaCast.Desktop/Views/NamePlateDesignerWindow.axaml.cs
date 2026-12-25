using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using EcclesiaCast.Core.Presentation;
using Avalonia.Controls.Primitives;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Views;

/// <summary>
/// «✏ Diseñar…» of the «Placas» tab, as <c>NamePlateDesignerWindow</c> of WPF:
/// the church's name plate styles, with every option and a preview that changes
/// as they are touched. Nothing is kept until «Guardar». What it decides is in
/// <see cref="NamePlateDesignerViewModel"/>; the window only moves the fields to
/// and from a style and draws the preview.
/// </summary>
public sealed partial class NamePlateDesignerWindow : Window
{
    private readonly NamePlateDesignerViewModel _vm;
    private bool _loading;

    /// <param name="canvas">The shape to look at the plate in; null is 16:9.</param>
    public NamePlateDesignerWindow(NamePlateDesignerViewModel viewModel, SlideCanvas? canvas = null)
    {
        InitializeComponent();
        ShapeBar.Chosen += onScreenShape => ApplyShape(DesignShapes.CanvasFor(onScreenShape));
        ApplyShape(canvas ?? SlideCanvas.Design);
        _vm = viewModel;
        Preview.Slide = new SlideContent(NamePlateDesignerViewModel.SampleLyric);

        FontBox.ItemsSource = _vm.FontNames;
        RoleFontBox.ItemsSource = FontBox.ItemsSource;
        EnterBox.ItemsSource = NamePlateDesignerViewModel.EnterNames;
        ExitBox.ItemsSource = NamePlateDesignerViewModel.ExitNames;
        DesignBox.ItemsSource = NamePlateDesignerViewModel.DesignNames;
        IconBox.ItemsSource = NamePlateDesignerViewModel.IconNames;

        StyleList.SelectionChanged += (_, _) => StyleChanged();

        // The text changes on the spot (TextChanged comes later, when the fields are
        // no longer loading, and would count a look as an edit: guide, 2.1).
        foreach (var box in new[]
                 {
                     NameBox, BackColorBox, AccentColorBox, NameColorBox, RoleColorBox, Accent2Box, ExtraBox, TagBox,
                 })
        {
            box.PropertyChanged += (_, e) =>
            {
                if (e.Property == TextBox.TextProperty)
                    AnyChanged();
            };
        }

        foreach (var combo in new[] { AccentBox, AlignBox, EnterBox, ExitBox, DesignBox, IconBox })
            combo.SelectionChanged += (_, _) => AnyChanged();
        FontBox.SelectionChanged += (_, _) => AnyChanged(FontBox.SelectedItem as string);
        FontBox.LostFocus += (_, _) => AnyChanged();
        RoleFontBox.SelectionChanged += (_, _) => AnyChanged(roleFont: RoleFontBox.SelectedItem as string);
        RoleFontBox.LostFocus += (_, _) => AnyChanged();

        OpacitySlider.PropertyChanged += (_, e) =>
        {
            if (e.Property == RangeBase.ValueProperty)
                AnyChanged();
        };

        foreach (var field in new[]
                 {
                     CornerField, WidthField, HeightField, AccentField, NameSizeField, RoleSizeField,
                     BottomField, SideField, EnterMsField, ExitMsField, ScaleField,
                 })
            field.ValueChanged += (_, _) => AnyChanged();

        foreach (var check in new[] { NameOnAccentCheck, BoldCheck, UpperCheck, ShadowCheck, RoundCheck, DecorCheck })
            check.IsCheckedChanged += (_, _) => AnyChanged();

        _vm.PreviewChanged += PreviewChanged;
        Closed += (_, _) => _vm.PreviewChanged -= PreviewChanged;

        // No default button here: Enter does nothing on a toggle, an option or a closed list.
        WpfEnter.IgnoredByTogglesAndLists(this);

        Load();
    }

    /// <summary>True when the operator saved (WPF's DialogResult).</summary>
    public bool Saved { get; private set; }

    /// <summary>What «Guardar» hands back.</summary>
    public NamePlateDesignerResult Design => _vm.Design;

    /// <summary>The shape the plate is looked at in (tanda U).</summary>
    private void ApplyShape(SlideCanvas canvas)
    {
        Preview.CanvasSource = new OutputCanvas(canvas);
        PreviewBox.AspectRatio = canvas.Ratio;
        ShapeBar.Show(canvas);
    }

    // ── La lista ─────────────────────────────────────────────────

    /// <summary>The list, the options and the preview, as the view model has them.</summary>
    private void Load()
    {
        RefreshList();
        if (_vm.Index >= 0)
            LoadControls(_vm.Selected);
        ShowPreview();
    }

    private void RefreshList()
    {
        _loading = true;
        StyleList.ItemsSource = _vm.StyleNames;
        StyleList.SelectedIndex = _vm.Index;
        _loading = false;
        DeleteButton.IsEnabled = _vm.CanDelete;
    }

    private void StyleChanged()
    {
        if (_loading || StyleList.SelectedIndex < 0)
            return;

        _vm.Select(StyleList.SelectedIndex);
        LoadControls(_vm.Selected);
    }

    private void Added()
    {
        Load();
        NameBox.Focus();
        NameBox.SelectAll();
    }

    private void New_Click(object? sender, RoutedEventArgs e)
    {
        _vm.New();
        Added();
    }

    private void Duplicate_Click(object? sender, RoutedEventArgs e)
    {
        _vm.Duplicate();
        Added();
    }

    private void Delete_Click(object? sender, RoutedEventArgs e)
    {
        if (_vm.Delete())
            Load();
    }

    private void Restore_Click(object? sender, RoutedEventArgs e)
    {
        if (_vm.Restore())
            Load();
    }

    // ── Los controles ────────────────────────────────────────────

    private void LoadControls(NamePlateStyle s)
    {
        _loading = true;
        NameBox.Text = s.Name;
        BackColorBox.Text = s.BackgroundColor;
        OpacitySlider.Value = s.BackgroundOpacity;
        CornerField.SetSilently(s.CornerRadius);
        WidthField.SetSilently(s.Width);
        HeightField.SetSilently(s.Height);
        AccentBox.SelectedIndex = (int)s.Accent;
        AccentColorBox.Text = s.AccentColor;
        AccentField.SetSilently(s.AccentThickness);
        NameOnAccentCheck.IsChecked = s.NameOnAccent;
        FontBox.Text = s.FontFamily;
        NameColorBox.Text = s.NameColor;
        NameSizeField.SetSilently(s.NameSize);
        RoleColorBox.Text = s.RoleColor;
        RoleSizeField.SetSilently(s.RoleSize);
        BoldCheck.IsChecked = s.NameBold;
        UpperCheck.IsChecked = s.Uppercase;
        ShadowCheck.IsChecked = s.TextShadow;
        AlignBox.SelectedIndex = (int)s.Align;
        BottomField.SetSilently(s.MarginBottom);
        SideField.SetSilently(s.MarginSide);
        EnterBox.SelectedIndex = NamePlateDesignerViewModel.EnterIndex(s.Enter);
        EnterMsField.SetSilently(s.EnterMs);
        ExitBox.SelectedIndex = NamePlateDesignerViewModel.ExitIndex(s.Exit);
        ExitMsField.SetSilently(s.ExitMs);
        DesignBox.SelectedIndex = (int)s.Design;
        ScaleField.SetSilently(s.Scale);
        Accent2Box.Text = s.AccentColor2;
        ExtraBox.Text = s.ExtraColor;
        IconBox.SelectedIndex = (int)s.Icon;
        TagBox.Text = s.DefaultTag;
        RoundCheck.IsChecked = s.RoundPhoto;
        DecorCheck.IsChecked = s.Decorations;
        RoleFontBox.Text = s.RoleFontFamily;
        _loading = false;
        ShowOptionsFor(s.Design);
        PaintSwatches();
    }

    /// <summary>Only the options the design draws (as WPF's ShowOptionsFor).</summary>
    private void ShowOptionsFor(NamePlateDesign design)
    {
        var classic = NamePlateDesignerViewModel.IsClassic(design);
        DesignOptions.IsVisible = !classic;
        AccentWhereRow.IsVisible = AccentThicknessRow.IsVisible = NameOnAccentCheck.IsVisible = classic;
        HeightRow.IsVisible = classic;
    }

    /// <summary>The style as the fields say.</summary>
    /// <param name="font">The font just chosen in the list (its text may not have caught up yet).</param>
    /// <param name="roleFont">The same for the second line's font.</param>
    private NamePlateStyle ReadControls(string? font, string? roleFont) => _vm.Selected with
    {
        Name = NameBox.Text ?? string.Empty,
        BackgroundColor = BackColorBox.Text ?? string.Empty,
        BackgroundOpacity = (int)Math.Round(OpacitySlider.Value),
        CornerRadius = (int)CornerField.Value,
        Width = (int)WidthField.Value,
        Height = (int)HeightField.Value,
        Accent = (NamePlateAccent)NamePlateDesignerViewModel.Option(AccentBox.SelectedIndex),
        AccentColor = AccentColorBox.Text ?? string.Empty,
        AccentThickness = (int)AccentField.Value,
        NameOnAccent = NameOnAccentCheck.IsChecked == true,
        FontFamily = font ?? FontBox.Text ?? string.Empty,
        NameColor = NameColorBox.Text ?? string.Empty,
        NameSize = (int)NameSizeField.Value,
        RoleColor = RoleColorBox.Text ?? string.Empty,
        RoleSize = (int)RoleSizeField.Value,
        NameBold = BoldCheck.IsChecked == true,
        Uppercase = UpperCheck.IsChecked == true,
        TextShadow = ShadowCheck.IsChecked == true,
        Align = (NamePlateAlign)NamePlateDesignerViewModel.Option(AlignBox.SelectedIndex),
        MarginBottom = (int)BottomField.Value,
        MarginSide = (int)SideField.Value,
        Enter = NamePlateDesignerViewModel.EnterAt(EnterBox.SelectedIndex),
        EnterMs = (int)EnterMsField.Value,
        Exit = NamePlateDesignerViewModel.ExitAt(ExitBox.SelectedIndex),
        ExitMs = (int)ExitMsField.Value,
        Design = (NamePlateDesign)NamePlateDesignerViewModel.Option(DesignBox.SelectedIndex),
        Scale = (int)ScaleField.Value,
        AccentColor2 = Accent2Box.Text ?? string.Empty,
        ExtraColor = ExtraBox.Text ?? string.Empty,
        Icon = (NamePlateIcon)NamePlateDesignerViewModel.Option(IconBox.SelectedIndex),
        DefaultTag = TagBox.Text ?? string.Empty,
        RoundPhoto = RoundCheck.IsChecked == true,
        Decorations = DecorCheck.IsChecked == true,
        RoleFontFamily = roleFont ?? RoleFontBox.Text ?? string.Empty,
    };

    /// <summary>Any option touched: the style takes it and the preview shows it.</summary>
    private void AnyChanged(string? font = null, string? roleFont = null)
    {
        if (_loading || _vm.Index < 0)
            return;

        var style = ReadControls(font, roleFont);
        ShowOptionsFor(style.Design);
        if (_vm.Apply(style))
            RefreshList();
        PaintSwatches();
    }

    private void Pick_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is not Control { Tag: string boxName } || this.FindControl<TextBox>(boxName) is not { } box)
            return;

        if (_vm.PickColor(box.Text) is { } picked)
            box.Text = picked; // the style takes it
    }

    private void PaintSwatches()
    {
        static IBrush Of(string? typed) => new SolidColorBrush(Color.Parse(NamePlateDesignerViewModel.Swatch(typed)));

        BackSwatch.Background = Of(BackColorBox.Text);
        AccentSwatch.Background = Of(AccentColorBox.Text);
        NameSwatch.Background = Of(NameColorBox.Text);
        RoleSwatch.Background = Of(RoleColorBox.Text);
        Accent2Swatch.Background = Of(Accent2Box.Text);
        ExtraSwatch.Background = Of(ExtraBox.Text);
    }

    // ── La vista previa ──────────────────────────────────────────

    private void PreviewChanged(object? sender, EventArgs e) => ShowPreview();

    private void ShowPreview()
    {
        var preview = _vm.Preview;
        Preview.AnimateTransitions = preview.Animate;
        Preview.NamePlate = preview.Plate;
    }

    private void PlayIn_Click(object? sender, RoutedEventArgs e) => _vm.PlayIn();

    private void PlayOut_Click(object? sender, RoutedEventArgs e) => _vm.PlayOut();

    private void Save_Click(object? sender, RoutedEventArgs e)
    {
        Saved = true;
        Close();
    }

    private void Cancel_Click(object? sender, RoutedEventArgs e) => Close();
}
