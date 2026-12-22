using Avalonia.Controls;
using Avalonia.Interactivity;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Views;

/// <summary>
/// «Restaurar desde una copia» (tanda 28o): what the copy holds, which kinds
/// come back and whether they are added to what is here or take its place, as
/// WPF's BackupRestoreWindow. The list, the summary and what «Reemplazar» says
/// are in <see cref="BackupRestoreViewModel"/>.
/// </summary>
public sealed partial class BackupRestoreWindow : Window
{
    private readonly BackupRestoreViewModel _viewModel;

    public BackupRestoreWindow(BackupRestoreViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = viewModel;
    }

    /// <summary>True when the operator went on with what is ticked.</summary>
    public bool Accepted { get; private set; }

    private void CheckAll_Click(object? sender, RoutedEventArgs e) => _viewModel.CheckAll();

    private void CheckNone_Click(object? sender, RoutedEventArgs e) => _viewModel.CheckNone();

    private void Accept_Click(object? sender, RoutedEventArgs e)
    {
        if (!_viewModel.CanAccept)
            return;
        Accepted = true;
        Close();
    }

    private void Cancel_Click(object? sender, RoutedEventArgs e) => Close();
}
