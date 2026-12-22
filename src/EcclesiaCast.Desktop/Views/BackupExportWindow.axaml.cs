using Avalonia.Controls;
using Avalonia.Interactivity;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Views;

/// <summary>
/// «Guardar una copia de la biblioteca» (tanda 28o): which files go inside,
/// one tick per group, as WPF's BackupExportWindow. What it lists, the total
/// and the warning are in <see cref="BackupExportViewModel"/>.
/// </summary>
public sealed partial class BackupExportWindow : Window
{
    private readonly BackupExportViewModel _viewModel;

    public BackupExportWindow(BackupExportViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = viewModel;
    }

    /// <summary>True when the operator went on to save it.</summary>
    public bool Accepted { get; private set; }

    private void CheckAll_Click(object? sender, RoutedEventArgs e) => _viewModel.CheckAll();

    private void CheckNone_Click(object? sender, RoutedEventArgs e) => _viewModel.CheckNone();

    private void Accept_Click(object? sender, RoutedEventArgs e)
    {
        Accepted = true;
        Close();
    }

    private void Cancel_Click(object? sender, RoutedEventArgs e) => Close();
}
