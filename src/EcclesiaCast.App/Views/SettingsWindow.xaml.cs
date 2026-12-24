using System.Windows;

namespace EcclesiaCast.App.Views;

/// <summary>
/// All the preferences in one place, sections on the left and their content on
/// the right. It holds no state of its own: every control is bound to the same
/// properties and commands the menus use. To add a section, add a pill and a
/// panel in the XAML (one panel per section).
/// </summary>
public partial class SettingsWindow : Window
{
    private readonly ISettingsHost _main;

    public SettingsWindow(ISettingsHost main)
    {
        InitializeComponent();
        _main = main;
        LearningRadio.IsChecked = !main.IsAdvancedUi;
        AdvancedRadio.IsChecked = main.IsAdvancedUi;
    }

    // La ventana se abre sin ShowDialog: IsCancel sola no la cierra.
    private void Close_Click(object sender, RoutedEventArgs e) => Close();

    /// <summary>The test pattern is only for while the LED area is being set: it goes with the window.</summary>
    protected override void OnClosed(EventArgs e)
    {
        if (DataContext is Presentation.ViewModels.MainViewModel { IsTestPatternShown: true } vm)
            vm.IsTestPatternShown = false;
        base.OnClosed(e);
    }

    // ── Pantalla LED ─────────────────────────────────────────────

    private void TestPattern_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is Presentation.ViewModels.MainViewModel vm)
            vm.IsTestPatternShown = !vm.IsTestPatternShown;
    }

    /// <summary>↑ and ↓ move the number by 1 (10 with Shift), so the pattern can be lined up watching the screen.</summary>
    private void AreaField_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (sender is not System.Windows.Controls.TextBox box
            || e.Key is not (System.Windows.Input.Key.Up or System.Windows.Input.Key.Down))
            return;

        e.Handled = true;
        if (!int.TryParse(box.Text, out var value))
            return;

        var step = (System.Windows.Input.Keyboard.Modifiers & System.Windows.Input.ModifierKeys.Shift) != 0 ? 10 : 1;
        box.Text = Math.Max(0, value + (e.Key == System.Windows.Input.Key.Up ? step : -step)).ToString();
        Commit(box);
        box.CaretIndex = box.Text.Length;
    }

    /// <summary>Enter takes the number without leaving the field.</summary>
    private void AreaField_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == System.Windows.Input.Key.Enter && sender is System.Windows.Controls.TextBox box)
        {
            e.Handled = true;
            Commit(box);
        }
    }

    private static void Commit(System.Windows.Controls.TextBox box) =>
        box.GetBindingExpression(System.Windows.Controls.TextBox.TextProperty)?.UpdateSource();

    private void RestartSound_Click(object sender, RoutedEventArgs e) => _main.RestartSound();

    private void Listening_Click(object sender, RoutedEventArgs e)
    {
        // Its window is not modal and belongs to the main one: this one
        // closes so it is not left underneath.
        Close();
        _main.OpenListening();
    }

    private void Transitions_Click(object sender, RoutedEventArgs e) => _main.OpenTransitions(this);

    private void NewVideoColor_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is Presentation.ViewModels.MainViewModel vm
            && _main.PickColor(vm.NewVideoFitColor) is { } picked)
            vm.NewVideoFitColor = picked;
    }

    private void LearningRadio_Click(object sender, RoutedEventArgs e) => _main.SetUiMode(advanced: false);

    private void AdvancedRadio_Click(object sender, RoutedEventArgs e) => _main.SetUiMode(advanced: true);

    // ── Atajos ───────────────────────────────────────────────────

    /// <summary>The line whose key is being chosen: the next key pressed goes to it.</summary>
    private ShortcutRow? _capturing;

    private void ShortcutsPill_Checked(object sender, RoutedEventArgs e) => LoadShortcutRows();

    private void LoadShortcutRows()
    {
        if (DataContext is not Presentation.ViewModels.MainViewModel vm)
            return;

        _capturing = null;
        var rows = new List<ShortcutRow>();
        string? group = null;
        foreach (var action in vm.ShortcutActions())
        {
            rows.Add(new ShortcutRow(action, vm.Shortcuts.For(action.Id), startsGroup: action.Group != group));
            group = action.Group;
        }

        ShortcutList.ItemsSource = rows;
    }

    private void ShortcutKey_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { Tag: ShortcutRow row })
            return;

        _capturing?.StopCapture();
        _capturing = row;
        row.StartCapture();
        ShowShortcutMessage(null);
    }

    private void ShortcutClear_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { Tag: ShortcutRow row } || DataContext is not Presentation.ViewModels.MainViewModel vm)
            return;

        vm.AssignShortcut(row.Action.Id, null);
        _capturing?.StopCapture();
        _capturing = null;
        row.SetKey(null);
        ShowShortcutMessage(null);
    }

    /// <summary>While a line waits for its key, every key goes to it (Esc gives up).</summary>
    protected override void OnPreviewKeyDown(System.Windows.Input.KeyEventArgs e)
    {
        if (_capturing is not { } row || DataContext is not Presentation.ViewModels.MainViewModel vm)
        {
            base.OnPreviewKeyDown(e);
            return;
        }

        e.Handled = true;
        var key = Services.ShortcutKeys.RealKey(e);
        if (Services.ShortcutKeys.IsModifierOnly(key))
            return;

        var modifiers = System.Windows.Input.Keyboard.Modifiers;
        if (key == System.Windows.Input.Key.Escape && modifiers == System.Windows.Input.ModifierKeys.None)
        {
            row.StopCapture();
            _capturing = null;
            ShowShortcutMessage(null);
            return;
        }

        var ctrl = (modifiers & System.Windows.Input.ModifierKeys.Control) != 0;
        var shift = (modifiers & System.Windows.Input.ModifierKeys.Shift) != 0;
        var alt = (modifiers & System.Windows.Input.ModifierKeys.Alt) != 0;
        var name = Services.ShortcutKeys.Name(key);

        // Not allowed, or already another action's: say why and keep waiting.
        var problem = Core.Ui.ShortcutRules.Check(ctrl, shift, alt, name)
                      ?? vm.AssignShortcut(row.Action.Id, new Core.Ui.ShortcutGesture(ctrl, shift, name));
        if (problem is not null)
        {
            ShowShortcutMessage(problem);
            return;
        }

        row.SetKey(vm.Shortcuts.For(row.Action.Id));
        _capturing = null;
        ShowShortcutMessage($"Listo: {row.KeyText} → {row.Action.Name}.");
    }

    private void ShowShortcutMessage(string? text)
    {
        ShortcutMessage.Text = text ?? string.Empty;
        ShortcutMessage.Visibility = string.IsNullOrEmpty(text) ? Visibility.Collapsed : Visibility.Visible;
    }

    /// <summary>One line of the list: the action and its key.</summary>
    private sealed class ShortcutRow(Core.Ui.ShortcutAction action, Core.Ui.ShortcutGesture? key, bool startsGroup)
        : CommunityToolkit.Mvvm.ComponentModel.ObservableObject
    {
        private Core.Ui.ShortcutGesture? _key = key;
        private bool _capturing;

        public Core.Ui.ShortcutAction Action { get; } = action;

        public bool StartsGroup { get; } = startsGroup;

        public bool HasKey => _key is not null && !_capturing;

        public string KeyText => _capturing ? "Apretá la tecla…" : _key?.ToString() ?? "Sin atajo";

        public void StartCapture() => Change(() => _capturing = true);

        public void StopCapture() => Change(() => _capturing = false);

        public void SetKey(Core.Ui.ShortcutGesture? key) => Change(() =>
        {
            _key = key;
            _capturing = false;
        });

        private void Change(System.Action change)
        {
            change();
            OnPropertyChanged(nameof(KeyText));
            OnPropertyChanged(nameof(HasKey));
        }
    }
}
