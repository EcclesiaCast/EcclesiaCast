using System.ComponentModel;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media.Imaging;
using Avalonia.VisualTree;
using EcclesiaCast.Core.Capture;
using EcclesiaCast.Desktop.Services;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Services;

namespace EcclesiaCast.Desktop.Views;

/// <summary>
/// The list of open windows the operator can put on the screen (WPF:
/// <c>WindowPickerWindow</c>). It only chooses: starting the capture is up to
/// whoever opened it.
/// </summary>
public partial class WindowPickerWindow : Window
{
    private readonly IWindowCapture _capture;

    public WindowPickerWindow(IWindowCapture capture, bool showCursor)
    {
        InitializeComponent();
        _capture = capture;
        CursorBox.IsChecked = showCursor;
        Reload();
    }

    /// <summary>What the operator chose; null when they cancelled.</summary>
    public WindowPick? Result { get; private set; }

    private void Reload()
    {
        var previous = (WindowList.SelectedItem as WindowChoice)?.Window.Handle;
        var choices = _capture.ListWindows().Select(w => new WindowChoice(w)).ToList();

        WindowList.ItemsSource = choices;
        WindowList.SelectedItem = choices.FirstOrDefault(c => c.Window.Handle == previous);
        EmptyText.IsVisible = choices.Count == 0;
        SetPickEnabled();
        if (_capture is IWindowFrames frames)
            _ = LoadIconsAsync(frames, choices);
    }

    /// <summary>The icons come after the list: reading them must not delay it.</summary>
    private static async Task LoadIconsAsync(IWindowFrames frames, IReadOnlyList<WindowChoice> choices)
    {
        foreach (var program in choices.GroupBy(c => c.Window.ProcessId))
        {
            if (await frames.IconOfAsync(program.Key) is not { } bytes)
                continue;

            try
            {
                var icon = new Bitmap(new MemoryStream(bytes));
                foreach (var choice in program)
                    choice.Icon = icon;
            }
            catch (Exception)
            {
                // A picture Avalonia cannot read: the row stays without it.
            }
        }
    }

    private void SetPickEnabled() =>
        ProjectButton.IsEnabled = SaveButton.IsEnabled = WindowList.SelectedItem is not null;

    private void Choose(WindowPick? pick)
    {
        Result = pick;
        Close();
    }

    private void ChooseSelected(bool save)
    {
        if (WindowList.SelectedItem is WindowChoice choice)
            Choose(new WindowPick(choice.Window, false, CursorBox.IsChecked == true, save));
    }

    private void Refresh_Click(object? sender, RoutedEventArgs e) => Reload();

    private void WindowList_SelectionChanged(object? sender, SelectionChangedEventArgs e) => SetPickEnabled();

    private void WindowList_DoubleTapped(object? sender, TappedEventArgs e)
    {
        // Only on a row: not on the scroll bar or the empty space.
        if ((e.Source as Avalonia.Visual)?.FindAncestorOfType<ListBoxItem>(includeSelf: true) is not null)
            ChooseSelected(save: false);
    }

    private void Project_Click(object? sender, RoutedEventArgs e) => ChooseSelected(save: false);

    private void Save_Click(object? sender, RoutedEventArgs e) => ChooseSelected(save: true);

    private void SystemPicker_Click(object? sender, RoutedEventArgs e) =>
        Choose(new WindowPick(null, true, CursorBox.IsChecked == true));

    private void Cancel_Click(object? sender, RoutedEventArgs e) => Choose(null);
}

/// <summary>One row of the list.</summary>
public sealed class WindowChoice(RawWindow window) : INotifyPropertyChanged
{
    private Bitmap? _icon;

    public RawWindow Window { get; } = window;

    public string Title => Window.Title;

    public string ProcessLabel => Window.ProcessName;

    public Bitmap? Icon
    {
        get => _icon;
        set
        {
            _icon = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Icon)));
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
}
