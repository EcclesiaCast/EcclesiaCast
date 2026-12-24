using System.ComponentModel;
using Avalonia.Controls;
using Avalonia.Interactivity;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Views;

/// <summary>
/// «Seguir la canción» (WPF: <c>ListeningWindow</c>): where the operator picks
/// the input, the way the program acts and turns listening on. It can stay
/// open beside the main window during the service, or be closed: listening
/// goes on either way.
/// </summary>
public partial class ListeningWindow : Window
{
    private readonly MainViewModel _main;

    public ListeningWindow(MainViewModel main)
    {
        InitializeComponent();
        DataContext = main;
        _main = main;
        main.RefreshListenDevicesCommand.Execute(null);

        RadioButton[] modes = [SuggestRadio, FollowRadio, AnticipateRadio];
        for (var i = 0; i < modes.Length; i++)
        {
            var mode = i;
            modes[i].IsCheckedChanged += (_, _) =>
            {
                if (modes[mode].IsChecked == true)
                    _main.ListenModeIndex = mode;
            };
        }

        ShowMode();
        main.PropertyChanged += OnMainChanged;
        Closed += (_, _) => main.PropertyChanged -= OnMainChanged;
    }

    private void OnMainChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.ListenModeIndex))
            ShowMode();
    }

    private void ShowMode()
    {
        var chosen = _main.ListenModeIndex switch
        {
            MainViewModel.ListenFollow => FollowRadio,
            MainViewModel.ListenAnticipate => AnticipateRadio,
            _ => SuggestRadio,
        };
        chosen.IsChecked = true;
    }

    private void Close_Click(object? sender, RoutedEventArgs e) => Close();
}
