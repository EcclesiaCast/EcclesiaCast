using Avalonia.Controls;
using Avalonia.Interactivity;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Presentation.Strings;

namespace EcclesiaCast.Desktop.Views;

/// <summary>A song that is not in the library yet, slide by slide, to decide whether to import it.</summary>
public sealed partial class SongPreviewWindow : Window
{
    public SongPreviewWindow(Song song, string fileName)
    {
        InitializeComponent();

        TitleText.Text = song.Artist.Length > 0 ? $"{song.Title}  ·  {song.Artist}" : song.Title;
        DetailText.Text = string.Format(Textos.Canciones_Vista_Detalle, fileName, song.Sections.Count);
        SlidesList.ItemsSource = song.Sections;
    }

    private void Close_Click(object? sender, RoutedEventArgs e) => Close();
}
