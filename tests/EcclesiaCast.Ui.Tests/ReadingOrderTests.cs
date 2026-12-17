using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;

namespace EcclesiaCast.Ui.Tests;

/// <summary>
/// The middle of the window swaps the panel and the template of its list
/// when the chapter is read (IsReading) instead of shown as cards. The first
/// verse used to flip that flag in the middle of loading the chapter and ended
/// up after the «SIGUIENTE» card. This is the same shape as MainWindow.xaml,
/// built in memory: no window, no Application, no running dispatcher.
/// </summary>
public class ReadingOrderTests
{
    private sealed class Host : INotifyPropertyChanged
    {
        private bool _isReading;

        public ObservableCollection<Row> Slides { get; } = [];

        public bool IsReading
        {
            get => _isReading;
            set
            {
                _isReading = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsReading)));
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
    }

    public sealed record Row(string Label, bool IsVerse);

    private const string Xaml = """
        <ItemsControl xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                      xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                      ItemsSource="{Binding Slides}">
          <ItemsControl.Resources>
            <DataTemplate x:Key="Reading"><TextBlock Text="{Binding Label}"/></DataTemplate>
          </ItemsControl.Resources>
          <ItemsControl.Style>
            <Style TargetType="ItemsControl">
              <Setter Property="ItemsPanel">
                <Setter.Value><ItemsPanelTemplate><WrapPanel/></ItemsPanelTemplate></Setter.Value>
              </Setter>
              <Setter Property="ItemTemplate">
                <Setter.Value><DataTemplate><Border><TextBlock Text="{Binding Label}"/></Border></DataTemplate></Setter.Value>
              </Setter>
              <Style.Triggers>
                <DataTrigger Binding="{Binding IsReading}" Value="True">
                  <Setter Property="ItemsPanel">
                    <Setter.Value><ItemsPanelTemplate><StackPanel/></ItemsPanelTemplate></Setter.Value>
                  </Setter>
                  <Setter Property="ItemTemplate" Value="{StaticResource Reading}"/>
                </DataTrigger>
              </Style.Triggers>
            </Style>
          </ItemsControl.Style>
        </ItemsControl>
        """;

    private static IReadOnlyList<string> ShownOrder(Action<Host> load)
    {
        IReadOnlyList<string> shown = [];
        var thread = new Thread(() =>
        {
            var host = new Host();
            var list = (ItemsControl)XamlReader.Parse(Xaml);
            list.DataContext = host;
            list.Measure(new Size(600, 2000));
            list.Arrange(new Rect(0, 0, 600, 2000));
            list.UpdateLayout();

            load(host);

            list.Measure(new Size(600, 2000));
            list.Arrange(new Rect(0, 0, 600, 2000));
            list.UpdateLayout();

            shown = Enumerable.Range(0, list.Items.Count)
                .Select(i => ((ContentPresenter)list.ItemContainerGenerator.ContainerFromIndex(i)))
                .Select(c => ((Row)c.Content).Label)
                .ToList();
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        return shown;
    }

    private static readonly string[] Expected = ["ANTERIOR", "2:1", "2:2", "2:3", "SIGUIENTE"];

    private static void Fill(Host host, bool flagWhenFirstVerseArrives)
    {
        host.Slides.Add(new Row("ANTERIOR", false));
        foreach (var verse in new[] { "2:1", "2:2", "2:3" })
        {
            host.Slides.Add(new Row(verse, true));
            if (flagWhenFirstVerseArrives)
                host.IsReading = true;
        }

        host.Slides.Add(new Row("SIGUIENTE", false));
    }

    [Fact]
    public void Flag_turned_on_once_loading_ends_keeps_the_order() =>
        Assert.Equal(Expected, ShownOrder(host =>
        {
            Fill(host, flagWhenFirstVerseArrives: false);
            host.IsReading = true;
        }));

    [Fact]
    public void Flag_already_on_keeps_the_order() =>
        Assert.Equal(Expected, ShownOrder(host =>
        {
            host.IsReading = true;
            host.Slides.Clear();
            Fill(host, flagWhenFirstVerseArrives: false);
        }));

    [Fact]
    public void Flag_turned_on_while_loading_shows_every_row_once()
    {
        // The case the view model no longer lets happen. Whatever WPF does
        // with the order, no row may be lost or repeated.
        var shown = ShownOrder(host => Fill(host, flagWhenFirstVerseArrives: true));
        Assert.Equal(Expected.OrderBy(x => x), shown.OrderBy(x => x));
    }
}

internal static class Ext
{
    public static T With<T>(this T value, Action<T> action)
    {
        action(value);
        return value;
    }
}
