using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using EcclesiaCast.Presentation.Strings;

namespace EcclesiaCast.Desktop.Views;

/// <summary>Ayuda → «Qué falta en Mac»: <see cref="MissingOnMac"/> for this version.</summary>
public sealed partial class MissingOnMacWindow : Window
{
    public MissingOnMacWindow(string version)
    {
        InitializeComponent();
        VersionText.Text = string.Format(Textos.Falta_Version, version);

        foreach (var group in MissingOnMac.Groups)
        {
            List.Children.Add(new TextBlock
            {
                Text = group.Title,
                FontSize = 15,
                FontWeight = FontWeight.SemiBold,
                Margin = new Thickness(0, 14, 0, 0),
            });
            foreach (var item in group.Items)
            {
                List.Children.Add(new TextBlock
                {
                    Text = item.Title,
                    FontSize = 13,
                    FontWeight = FontWeight.SemiBold,
                    Margin = new Thickness(0, 10, 0, 2),
                });
                var detail = new TextBlock { Text = item.Detail, FontSize = 12 };
                detail[!TextBlock.ForegroundProperty] = this.GetResourceObservable("MutedBrush").ToBinding();
                List.Children.Add(detail);
            }
        }
    }

    private void Close_Click(object? sender, RoutedEventArgs e) => Close();
}
