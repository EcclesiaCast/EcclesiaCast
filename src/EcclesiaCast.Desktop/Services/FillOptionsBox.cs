using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Services;

/// <summary>
/// The list of pictures that can fill the borders of a logo or a media, with
/// the order and the headings of <see cref="FillOptionGroups"/>. Avalonia's
/// lists have no groups, so each heading is a row that cannot be chosen.
/// </summary>
internal static class FillOptionsBox
{
    /// <summary>
    /// Fills <paramref name="box"/> with <paramref name="options"/>, which must
    /// already come with the special choices first and the library after them.
    /// The box is read and set with <see cref="Selected"/> and <see cref="Select"/>.
    /// </summary>
    public static void Fill(ComboBox box, IEnumerable<MediaItem> options)
    {
        var rows = new List<ComboBoxItem>();
        string? group = null;
        foreach (var option in FillOptionGroups.Order(options))
        {
            var heading = FillOptionGroups.GroupOf(option);
            if (heading != group)
            {
                group = heading;
                rows.Add(Heading(heading));
            }

            rows.Add(new ComboBoxItem { Content = option.Name, Tag = option });
        }

        box.ItemsSource = rows;
    }

    /// <summary>The picture chosen, or null.</summary>
    public static MediaItem? Selected(ComboBox box) => (box.SelectedItem as ComboBoxItem)?.Tag as MediaItem;

    public static void Select(ComboBox box, MediaItem? option) =>
        box.SelectedItem = (box.ItemsSource as IEnumerable<ComboBoxItem>)?
            .FirstOrDefault(row => row.Tag is MediaItem item && ReferenceEquals(item, option));

    private static ComboBoxItem Heading(string text) => new()
    {
        IsEnabled = false,
        Padding = new Thickness(4, 6, 0, 2),
        Content = new TextBlock
        {
            Text = text,
            FontSize = 10,
            FontWeight = FontWeight.SemiBold,
            Foreground = new SolidColorBrush(Color.Parse("#8A93A6")),
        },
    };
}
