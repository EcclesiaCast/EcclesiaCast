using System.Globalization;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Markup;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.App.Services;

/// <summary>
/// The list of pictures that can fill the borders of a logo or a media, drawn
/// with the order and the headings of <see cref="FillOptionGroups"/>.
/// </summary>
internal static class FillOptionsBox
{
    /// <summary>
    /// Fills <paramref name="box"/> with <paramref name="options"/>, which must
    /// already come with the special choices first and the library after them.
    /// </summary>
    public static void Fill(ComboBox box, IEnumerable<MediaItem> options)
    {
        var view = new ListCollectionView(FillOptionGroups.Order(options).ToList());
        view.GroupDescriptions.Add(new PropertyGroupDescription(null, new GroupNameConverter()));

        box.GroupStyle.Clear();
        box.GroupStyle.Add(new GroupStyle
        {
            HeaderTemplate = (System.Windows.DataTemplate)XamlReader.Parse(
                "<DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>" +
                "<TextBlock Text='{Binding Name}' FontSize='10' FontWeight='SemiBold' Margin='4,6,0,2' Foreground='#8A93A6'/>" +
                "</DataTemplate>"),
        });
        box.ItemsSource = view;
    }

    private sealed class GroupNameConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
            value is MediaItem item ? FillOptionGroups.GroupOf(item) : string.Empty;

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
            throw new NotSupportedException();
    }
}
