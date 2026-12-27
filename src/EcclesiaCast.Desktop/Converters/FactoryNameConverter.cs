using System.Globalization;
using Avalonia.Data.Converters;
using EcclesiaCast.Core.Localization;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Presentation.Strings;

namespace EcclesiaCast.Desktop.Converters;

/// <summary>
/// A name the program comes with, shown in its language (<see cref="FactoryNames"/>):
/// only what is drawn changes, the list still holds the saved one.
/// Used as {x:Static conv:FactoryNameConverter.MediaTab}.
/// </summary>
public sealed class FactoryNameConverter(Func<object, string> show) : IValueConverter
{
    public static readonly IValueConverter NamePlate = Of(FactoryKind.NamePlate);
    public static readonly IValueConverter MediaTab = Of(FactoryKind.MediaTab);
    public static readonly IValueConverter Theme = Of(FactoryKind.Theme);
    public static readonly IValueConverter ThemeDescription =
        new FactoryNameConverter(v => FactoryNames.Description(FactoryKind.Theme, (string)v));

    /// <summary>A text of Core that stays in Spanish as a value (the kind of a comment).</summary>
    public static readonly IValueConverter Message = new FactoryNameConverter(v => Say.T((string)v));

    /// <summary>The name and the tip of a card of the gallery of looks, which says what kind it is.</summary>
    public static readonly IValueConverter LookName = new FactoryNameConverter(v =>
        v is LookChoice look ? FactoryNames.Look(look) : string.Empty);

    public static readonly IValueConverter LookDescription = new FactoryNameConverter(v =>
        v is LookChoice look ? FactoryNames.LookDescription(look) : string.Empty);

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is null ? null : show(value);

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();

    private static IValueConverter Of(FactoryKind kind) =>
        new FactoryNameConverter(v => FactoryNames.Name(kind, v.ToString()!));
}
