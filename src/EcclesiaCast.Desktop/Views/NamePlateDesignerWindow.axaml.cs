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

    public NamePlateDesignerWindow(NamePlateDesignerViewModel viewModel)
    {
        InitializeComponent();
        _vm = viewModel;
        Preview.Slide = new SlideContent(NamePlateDesignerViewModel.SampleLyric);

        FontBox.ItemsSource = _vm.FontNames;
        EnterBox.ItemsSource = NamePlateDesignerViewModel.EnterNames;
        ExitBox.ItemsSource = NamePlateDesignerViewModel.ExitNames;

        StyleList.SelectionChanged += (_, _) => StyleChanged();

        // The text changes on the spot (TextChanged comes later, when the fields are
        // no longer loading, and would count a look as an edit: guide, 2.1).
        foreach (var box in new[] { NameBox, BackColorBox, AccentColorBox, NameColorBox, RoleColorBox })
        {
            box.PropertyChanged += (_, e) =>
            {
                if (e.Property == TextBox.TextProperty)
                    AnyChanged();
            };
        }

        foreach (var combo in new[] { AccentBox, AlignBox, EnterBox, ExitBox })
            combo.SelectionChanged += (_, _) => AnyChanged();
        FontBox.SelectionChanged += (_, _) => AnyChanged(FontBox.SelectedItem as string);
        FontBox.LostFocus += (_, _) => AnyChanged();

        OpacitySlider.PropertyChanged += (_, e) =>
        {
            if (e.Property == RangeBase.ValueProperty)
                AnyChanged();
        };

        foreach (var field in new[]
                 {
                     CornerField, WidthField, HeightField, AccentField, NameSizeField, RoleSizeField,
                     BottomField, SideField, EnterMsField, ExitMsField,
                 })
            field.ValueChanged += (_, _) => AnyChanged();

        foreach (var check in new[] { NameOnAccentCheck, BoldCheck, UpperCheck, ShadowCheck })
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
        _loading = false;
        PaintSwatches();
    }

    /// <summary>
    /// The style as the fields say. What this window does not show yet (the
    /// designs of 1.6.1 and their options) stays as the style had it.
    /// </summary>
    /// <param name="font">The font just chosen in the list (its text may not have caught up yet).</param>
    private NamePlateStyle ReadControls(string? font) => _vm.Selected with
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
    };

    /// <summary>Any option touched: the style takes it and the preview shows it.</summary>
    private void AnyChanged(string? font = null)
    {
        if (_loading || _vm.Index < 0)
            return;

        if (_vm.Apply(ReadControls(font)))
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
