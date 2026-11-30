using System.Windows;
using EcclesiaCast.Core.Songs;

namespace EcclesiaCast.App.Views;

/// <summary>A song that is not in the library yet, slide by slide, to decide whether to import it.</summary>
public partial class SongPreviewWindow : Window
{
    public SongPreviewWindow(Song song, string fileName)
    {
        InitializeComponent();

        TitleText.Text = song.Artist.Length > 0 ? $"{song.Title}  ·  {song.Artist}" : song.Title;
        DetailText.Text = $"{fileName}  ·  {song.Sections.Count} diapositiva(s) con texto. "
            + "Después de importarla la podés corregir con el editor de canciones.";
        SlidesList.ItemsSource = song.Sections;
    }
}
