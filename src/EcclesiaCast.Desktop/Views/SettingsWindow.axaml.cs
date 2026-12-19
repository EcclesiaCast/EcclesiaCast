using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using EcclesiaCast.Core.Ui;
using EcclesiaCast.Desktop.Services;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.Strings;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Views;

/// <summary>
/// All the preferences in one place, sections on the left and their content on
/// the right. It holds no state of its own: every control is bound to the same
/// properties and commands the menus use; which sections there are and the
/// texts that name the system come from <see cref="SettingsViewModel"/>.
/// </summary>
public sealed partial class SettingsWindow : Window
{
    private readonly SettingsViewModel _viewModel;
    private readonly UiModeChoice _uiMode;
    private readonly IColorPicker _colors;
    private readonly MenuDialogs _menus;
    private readonly Action? _openListening;

    public SettingsWindow(
        SettingsViewModel viewModel, UiModeChoice uiMode, IColorPicker colors, MenuDialogs menus,
        Action? openListening = null)
    {
        InitializeComponent();
        _viewModel = viewModel;
        _uiMode = uiMode;
        _colors = colors;
        _menus = menus;
        _openListening = openListening;
        DataContext = viewModel.Main;

        ListeningPill.IsVisible = viewModel.ShowFollowSong;
        UpdateCheck.IsVisible = viewModel.ShowUpdateCheck;
        UpdatesPill.Content = viewModel.UpdatesTitle;
        UpdatesTitle.Text = viewModel.UpdatesTitle;
        SoundText.Text = viewModel.SoundText;
        LearningRadio.IsChecked = !uiMode.IsAdvanced;
        AdvancedRadio.IsChecked = uiMode.IsAdvanced;

        LanguageList.ItemsSource = viewModel.Languages;
        LanguageList.SelectedItem = viewModel.Language;
        LanguageRestart.IsVisible = viewModel.LanguageWaitsForRestart;
        LanguageList.SelectionChanged += Language_Changed;

        ShortcutsText.Text = viewModel.ShortcutsText;
        ShortcutsPill.IsCheckedChanged += (_, _) => LoadShortcutRows();

        AddHandler(KeyDownEvent, Capture_KeyDown, RoutingStrategies.Tunnel);
        AddHandler(KeyDownEvent, Enter_KeyDown, RoutingStrategies.Tunnel);
    }

    // ── Atajos ───────────────────────────────────────────────────

    /// <summary>The line whose key is being chosen: the next key pressed goes to it.</summary>
    private ShortcutRow? _capturing;

    private void LoadShortcutRows()
    {
        _capturing = null;
        ShowShortcutMessage(null);
        if (ShortcutsPill.IsChecked != true)
            return;

        var main = _viewModel.Main;
        var rows = new List<ShortcutRow>();
        string? group = null;
        foreach (var action in main.ShortcutActions())
        {
            rows.Add(new ShortcutRow(action, main.Shortcuts.For(action.Id), startsGroup: action.Group != group));
            group = action.Group;
        }

        ShortcutList.ItemsSource = rows;
    }

    private void ShortcutKey_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is not Control { DataContext: ShortcutRow row })
            return;

        _capturing?.StopCapture();
        _capturing = row;
        row.StartCapture();
        ShowShortcutMessage(null);
    }

    private void ShortcutClear_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is not Control { DataContext: ShortcutRow row })
            return;

        _viewModel.Main.AssignShortcut(row.Action.Id, null);
        _capturing?.StopCapture();
        _capturing = null;
        row.SetKey(null);
        ShowShortcutMessage(null);
    }

    /// <summary>While a line waits for its key, every key goes to it (Esc gives up).</summary>
    private void Capture_KeyDown(object? sender, KeyEventArgs e)
    {
        if (_capturing is not { } row)
            return;

        e.Handled = true;
        if (ShortcutKeys.IsModifierOnly(e.Key))
            return;

        if (e.Key == Key.Escape && e.KeyModifiers == KeyModifiers.None)
        {
            row.StopCapture();
            _capturing = null;
            ShowShortcutMessage(null);
            return;
        }

        // Not allowed, or already another action's: say why and keep waiting.
        var problem = ShortcutKeys.Problem(e) ?? Assign(row, ShortcutKeys.Gesture(e)!.Value);
        if (problem is not null)
        {
            ShowShortcutMessage(problem);
            return;
        }

        row.SetKey(_viewModel.Main.Shortcuts.For(row.Action.Id));
        _capturing = null;
        ShowShortcutMessage(string.Format(Textos.Ajustes_Atajos_Listo, row.KeyText, row.Action.Name));
    }

    private string? Assign(ShortcutRow row, ShortcutGesture gesture)
    {
        var main = _viewModel.Main;
        // The notice of the view model names the keys as Windows does.
        if (CommandKey.IsMac && main.Shortcuts.ActionFor(gesture) is { } owner && owner != row.Action.Id)
            return string.Format(Textos.Atajos_Mac_DeOtro, ShortcutKeys.Display(gesture), main.ShortcutActionName(owner));

        return main.AssignShortcut(row.Action.Id, gesture);
    }

    private void ShowShortcutMessage(string? text)
    {
        ShortcutMessage.Text = text ?? string.Empty;
        ShortcutMessage.IsVisible = !string.IsNullOrEmpty(text);
    }

    /// <summary>
    /// Enter is «Cerrar», as in WPF. Here a pill, a box to tick or a closed
    /// list would keep the key for themselves.
    /// </summary>
    private void Enter_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter
            || FocusManager?.GetFocusedElement() is not (RadioButton or CheckBox or ComboBox { IsDropDownOpen: false }))
            return;

        e.Handled = true;
        Close();
    }

    /// <summary>The language is saved for the next opening; a note says so.</summary>
    private void Language_Changed(object? sender, SelectionChangedEventArgs e)
    {
        if (LanguageList.SelectedItem is not Presentation.Strings.UiLanguageOption chosen)
            return;

        _viewModel.Language = chosen;
        LanguageRestart.IsVisible = _viewModel.LanguageWaitsForRestart;
    }

    private void Close_Click(object? sender, RoutedEventArgs e) => Close();

    private void RestartSound_Click(object? sender, RoutedEventArgs e) => _viewModel.Main.RestartSound();

    private void Listening_Click(object? sender, RoutedEventArgs e)
    {
        // Its window is not modal and belongs to the main one: this one
        // closes so it is not left underneath.
        Close();
        _openListening?.Invoke();
    }

    private void Transitions_Click(object? sender, RoutedEventArgs e) => _menus.ShowTransitions();

    private void NewVideoColor_Click(object? sender, RoutedEventArgs e) => _viewModel.PickNewVideoColor(_colors);

    private void LearningRadio_Click(object? sender, RoutedEventArgs e) => _uiMode.Set(advanced: false);

    private void AdvancedRadio_Click(object? sender, RoutedEventArgs e) => _uiMode.Set(advanced: true);
}
