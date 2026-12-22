using Avalonia.Controls;
using Avalonia.Interactivity;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Views;

/// <summary>
/// «Ya tenés cosas con el mismo nombre» (tanda 28o): before adding a copy to
/// the library, what to do with each thing it shares by name (bring it as a
/// copy, put it over, leave it), as WPF's BackupConflictsWindow. The rows,
/// the filters and the tally are in <see cref="BackupConflictsViewModel"/>.
/// </summary>
public sealed partial class BackupConflictsWindow : Window
{
    private readonly BackupConflictsViewModel _viewModel;

    public BackupConflictsWindow(BackupConflictsViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = viewModel;
    }

    /// <summary>True when the operator went on to add it.</summary>
    public bool Accepted { get; private set; }

    private void AllCopy_Click(object? sender, RoutedEventArgs e) => _viewModel.AllCopy();

    private void AllReplace_Click(object? sender, RoutedEventArgs e) => _viewModel.AllReplace();

    private void AllSkip_Click(object? sender, RoutedEventArgs e) => _viewModel.AllSkip();

    private void AllSuggested_Click(object? sender, RoutedEventArgs e) => _viewModel.AllSuggested();

    private void Accept_Click(object? sender, RoutedEventArgs e)
    {
        Accepted = true;
        Close();
    }

    private void Cancel_Click(object? sender, RoutedEventArgs e) => Close();
}
