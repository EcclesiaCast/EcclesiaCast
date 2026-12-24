using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.App.Views;

/// <summary>
/// «✏ Diseñar…» of the «Placas» tab: the church's name plate styles, with
/// every option and a preview that changes as they are touched. Nothing is
/// kept until «Guardar». What it decides is in <see cref="NamePlateDesignerViewModel"/>;
/// the window only moves the fields to and from a style and draws the preview.
/// </summary>
public partial class NamePlateDesignerWindow : Window
{
    private readonly NamePlateDesignerViewModel _vm;
    private bool _loading;

    public NamePlateDesignerWindow(NamePlateDesignerViewModel viewModel, SlideCanvas canvas)
    {
        InitializeComponent();
        ShapeBar.Chosen += onScreenShape => ApplyShape(DesignShapes.CanvasFor(onScreenShape));
        ApplyShape(canvas);
        _vm = viewModel;

        FontBox.ItemsSource = _vm.FontNames;
        EnterBox.ItemsSource = NamePlateDesignerViewModel.EnterNames;
        ExitBox.ItemsSource = NamePlateDesignerViewModel.ExitNames;
        RoleFontBox.ItemsSource = FontBox.ItemsSource;
        DesignBox.ItemsSource = NamePlateDesignerViewModel.DesignNames;
        IconBox.ItemsSource = NamePlateDesignerViewModel.IconNames;

        _vm.PreviewChanged += PreviewChanged;
        Closed += (_, _) => _vm.PreviewChanged -= PreviewChanged;
        Load();
    }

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

    private void StyleList_SelectionChanged(object sender, SelectionChangedEventArgs e)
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

    private void New_Click(object sender, RoutedEventArgs e)
    {
        _vm.New();
        Added();
    }

    private void Duplicate_Click(object sender, RoutedEventArgs e)
    {
        _vm.Duplicate();
        Added();
    }

    private void Delete_Click(object sender, RoutedEventArgs e)
    {
        if (_vm.Delete())
            Load();
    }

    private void Restore_Click(object sender, RoutedEventArgs e)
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

    private NamePlateStyle ReadControls() => new()
    {
        Name = NameBox.Text,
        BackgroundColor = BackColorBox.Text,
        BackgroundOpacity = (int)Math.Round(OpacitySlider.Value),
        CornerRadius = (int)CornerField.Value,
        Width = (int)WidthField.Value,
        Height = (int)HeightField.Value,
        Accent = (NamePlateAccent)NamePlateDesignerViewModel.Option(AccentBox.SelectedIndex),
        AccentColor = AccentColorBox.Text,
        AccentThickness = (int)AccentField.Value,
        NameOnAccent = NameOnAccentCheck.IsChecked == true,
        FontFamily = FontBox.Text,
        NameColor = NameColorBox.Text,
        NameSize = (int)NameSizeField.Value,
        RoleColor = RoleColorBox.Text,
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
        AccentColor2 = Accent2Box.Text,
        ExtraColor = ExtraBox.Text,
        Icon = (NamePlateIcon)NamePlateDesignerViewModel.Option(IconBox.SelectedIndex),
        DefaultTag = TagBox.Text,
        RoundPhoto = RoundCheck.IsChecked == true,
        Decorations = DecorCheck.IsChecked == true,
        RoleFontFamily = RoleFontBox.Text,
    };

    /// <summary>Only the options the design draws.</summary>
    private void ShowOptionsFor(NamePlateDesign design)
    {
        static Visibility If(bool shown) => shown ? Visibility.Visible : Visibility.Collapsed;

        var classic = design == NamePlateDesign.Classic;
        DesignOptions.Visibility = If(!classic);
        AccentWhereRow.Visibility = AccentThicknessRow.Visibility = NameOnAccentCheck.Visibility = If(classic);
        HeightRow.Visibility = If(classic);
    }

    /// <summary>Any option touched: the style takes it and the preview shows it.</summary>
    private void Any_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading || _vm.Index < 0)
            return;

        var style = ReadControls();
        ShowOptionsFor(style.Design);
        if (_vm.Apply(style))
            RefreshList();
        PaintSwatches();
    }

    private void Pick_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { Tag: string boxName } || FindName(boxName) is not TextBox box)
            return;

        if (_vm.PickColor(box.Text) is { } picked)
            box.Text = picked; // runs Any_Changed
    }

    private void PaintSwatches()
    {
        static Brush Of(string? typed)
        {
            try
            {
                return new SolidColorBrush((Color)ColorConverter.ConvertFromString(NamePlateDesignerViewModel.Swatch(typed)));
            }
            catch (FormatException)
            {
                return Brushes.Black;
            }
        }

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

    private void PlayIn_Click(object sender, RoutedEventArgs e) => _vm.PlayIn();

    private void PlayOut_Click(object sender, RoutedEventArgs e) => _vm.PlayOut();

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
    }
}
