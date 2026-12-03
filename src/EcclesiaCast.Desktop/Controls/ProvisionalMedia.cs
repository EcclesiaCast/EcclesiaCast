using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Layout;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Controls;

/// <summary>
/// PROVISORIO. The background videos of the old test window (batch 13), in the
/// place of the media bar so the Mac can still be tried out. Every button is a
/// command of <see cref="MainViewModel"/> and every list one of its
/// collections; its look does not matter. Nothing is added to it: it leaves
/// with the real media bar (21).
/// </summary>
public sealed class ProvisionalMedia : UserControl
{
    private readonly MainViewModel _vm;
    private readonly ComboBox _tabs;
    private readonly ListBox _videos;

    public ProvisionalMedia(MainViewModel vm)
    {
        _vm = vm;

        _tabs = new ComboBox { ItemsSource = vm.MediaTabs, HorizontalAlignment = HorizontalAlignment.Stretch };
        _tabs.SelectionChanged += (_, _) =>
        {
            if (_tabs.SelectedItem is string tab && tab != vm.SelectedMediaTab)
                vm.SelectedMediaTab = tab;
        };
        _videos = new ListBox
        {
            ItemTemplate = new FuncDataTemplate<MediaItem>((item, _) => new TextBlock { Text = item?.Name }),
        };
        FillVideos();
        vm.MediaItems.CollectionChanged += (_, _) => FillVideos();

        var use = new Button { Content = "Usar de fondo", Margin = new Thickness(0, 6, 6, 0) };
        use.Click += (_, _) =>
        {
            if (_videos.SelectedItem is MediaItem video && vm.ApplyBackgroundCommand.CanExecute(video))
                vm.ApplyBackgroundCommand.Execute(video);
        };
        var remove = new Button { Content = "Sacar el fondo", Margin = new Thickness(0, 6, 0, 0), Command = vm.ClearBackgroundCommand };

        var buttons = new WrapPanel();
        buttons.Children.Add(use);
        buttons.Children.Add(remove);
        var side = new StackPanel { Width = 240, Margin = new Thickness(0, 0, 10, 0) };
        side.Children.Add(new TextBlock { Text = "Video de fondo (de la biblioteca)", Margin = new Thickness(0, 0, 0, 4) });
        side.Children.Add(_tabs);
        side.Children.Add(buttons);

        var all = new DockPanel { Margin = new Thickness(10, 0, 10, 8) };
        DockPanel.SetDock(side, Dock.Left);
        all.Children.Add(side);
        all.Children.Add(_videos);
        Content = all;

        vm.PropertyChanged += OnViewModelChanged;
        DetachedFromVisualTree += (_, _) => vm.PropertyChanged -= OnViewModelChanged;
        SyncTab();
    }

    private void OnViewModelChanged(object? sender, PropertyChangedEventArgs e) => SyncTab();

    private void SyncTab()
    {
        if (!Equals(_tabs.SelectedItem, _vm.SelectedMediaTab))
            _tabs.SelectedItem = _vm.SelectedMediaTab;
    }

    private void FillVideos()
    {
        var keep = _videos.SelectedItem;
        _videos.ItemsSource = _vm.MediaItems.Where(m => m.Type == MediaType.Video).ToList();
        _videos.SelectedItem = keep;
    }
}
