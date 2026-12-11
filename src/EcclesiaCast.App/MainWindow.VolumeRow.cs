using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace EcclesiaCast.App;

// Prueba.13 (11/12): en monitores chicos la fila de los controles del LIVE no
// alcanzaba y la barra del volumen desaparecía. El «100 %» sólo se muestra si,
// con él, a la barra le quedan al menos 80 de ancho.
public partial class MainWindow
{
    private const double VolumeSliderComfortWidth = 80;

    private void VolumeRow_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (sender is not Grid row) return;
        var percent = row.Children.OfType<TextBlock>().FirstOrDefault();
        if (percent is null) return;

        // Ancho del botón 🔊/🔇 + márgenes de la barra + el texto del % (34 de mínimo + 6 de margen)
        double button = row.Children.OfType<FrameworkElement>().FirstOrDefault()?.ActualWidth ?? 30;
        double needed = button + 6 + VolumeSliderComfortWidth + 40;
        var show = row.ActualWidth >= needed ? Visibility.Visible : Visibility.Collapsed;
        if (percent.Visibility != show) percent.Visibility = show;
    }
}
