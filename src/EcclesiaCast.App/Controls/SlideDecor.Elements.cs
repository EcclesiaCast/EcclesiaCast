using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using EcclesiaCast.Core.Presentation;

namespace EcclesiaCast.App.Controls;

/// <summary>The pictures and shapes of a slide, and the shadow and stroke of cards and codes.</summary>
public static partial class SlideDecor
{
    /// <summary>A picture with a longer side than this is read smaller: no screen shows more.</summary>
    private const int MaxPictureSide = 3840;

    /// <summary>Beyond this (over 12000×12000) a picture is not read at all: it would take all the memory.</summary>
    private const long MaxPicturePixels = 150_000_000;

    private static readonly Dictionary<string, BitmapSource?> Pictures = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>A picture of the images folder, read once; null when it is missing or unreadable.</summary>
    public static BitmapSource? Picture(string? name)
    {
        if (SlideImages.PathOf(name) is not { } path)
            return null;

        lock (Pictures)
        {
            if (Pictures.TryGetValue(path, out var cached))
                return cached;

            BitmapSource? picture = null;
            try
            {
                using var stream = File.OpenRead(path);
                var header = BitmapDecoder.Create(stream, BitmapCreateOptions.DelayCreation, BitmapCacheOption.None)
                    .Frames[0];
                var (width, height) = (header.PixelWidth, header.PixelHeight);
                if ((long)width * height > MaxPicturePixels)
                    throw new NotSupportedException($"La imagen es demasiado grande ({width}×{height}).");
                stream.Position = 0;
                var image = new BitmapImage();
                image.BeginInit();
                image.CacheOption = BitmapCacheOption.OnLoad;
                image.StreamSource = stream;
                if (width >= height && width > MaxPictureSide)
                    image.DecodePixelWidth = MaxPictureSide;
                else if (height > MaxPictureSide)
                    image.DecodePixelHeight = MaxPictureSide;
                image.EndInit();
                image.Freeze();
                picture = image;
            }
            catch (Exception ex) when (ex is IOException or NotSupportedException or FileFormatException
                                           or UnauthorizedAccessException or ArgumentException)
            {
                Serilog.Log.Warning(ex, "No se pudo leer la imagen {Path}", path);
            }

            Pictures[path] = picture;
            return picture;
        }
    }

    /// <summary>
    /// Whether a file is a picture that can be read, of a size that can be used. Its size is
    /// read before anything else, so a huge one is refused without opening it.
    /// </summary>
    public static bool CanRead(string path)
    {
        try
        {
            using var stream = File.OpenRead(path);
            var header = BitmapDecoder.Create(stream, BitmapCreateOptions.DelayCreation, BitmapCacheOption.None).Frames[0];
            if ((long)header.PixelWidth * header.PixelHeight > MaxPicturePixels)
                return false;

            // A small reading is enough to know the rest of it can be read.
            stream.Position = 0;
            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.DecodePixelWidth = 64;
            image.StreamSource = stream;
            image.EndInit();
            return true;
        }
        catch (Exception ex) when (ex is IOException or NotSupportedException or FileFormatException
                                       or UnauthorizedAccessException or ArgumentException or OverflowException
                                       or System.Runtime.InteropServices.COMException)
        {
            Serilog.Log.Warning(ex, "No se pudo leer la imagen {Path}", path);
            return false;
        }
    }

    /// <summary>
    /// The elements of one side of the words (<paramref name="behind"/> or in
    /// front), placed on <paramref name="canvas"/>.
    /// </summary>
    public static void AddElements(Canvas layer, IReadOnlyList<SlideElement> elements, bool behind, SlideCanvas canvas)
    {
        foreach (var element in elements)
        {
            if (element.Behind != behind)
                continue;

            var placed = element.On(canvas);
            var visual = Element(placed);
            Canvas.SetLeft(visual, placed.X);
            Canvas.SetTop(visual, placed.Y);
            layer.Children.Add(visual);
        }
    }

    /// <summary>One picture or shape, in a frame the size of its box.</summary>
    public static FrameworkElement Element(SlideElement element)
    {
        var width = Math.Max(1, element.Width);
        var height = Math.Max(1, element.Height);
        var holder = new Grid { Width = width, Height = height, Opacity = Math.Clamp(element.Opacity, 0, 1) };
        var stroke = element.Border is { Width: > 0 } border ? Brush(border.Color) : null;
        var thickness = stroke is null ? 0 : element.Border!.Width;

        if (element.Kind == ElementKind.Image)
        {
            if (Picture(element.Image) is not { } picture)
                return holder;

            // The stroke goes around the picture itself, not around its box.
            var scale = Math.Min(width / picture.PixelWidth, height / picture.PixelHeight);
            var fitted = new Grid { Width = picture.PixelWidth * scale, Height = picture.PixelHeight * scale };
            fitted.Children.Add(new Image { Source = picture, Stretch = Stretch.Fill, Effect = ShadowOf(element.Shadow) });
            if (stroke is not null)
                fitted.Children.Add(new Rectangle { Stroke = stroke, StrokeThickness = thickness });
            holder.Children.Add(fitted);
            return holder;
        }

        Shape shape;
        switch (element.Kind)
        {
            case ElementKind.Circle:
                var side = Math.Min(width, height);
                shape = new Ellipse { Width = side, Height = side };
                break;
            case ElementKind.Line:
                var line = Math.Max(1, element.Thickness);
                shape = width >= height
                    ? new Rectangle { Width = width, Height = line }
                    : new Rectangle { Width = line, Height = height };
                break;
            default:
                var radius = element.Kind == ElementKind.Rounded ? Math.Max(0, element.Corner) : 0;
                shape = new Rectangle { Width = width, Height = height, RadiusX = radius, RadiusY = radius };
                break;
        }

        shape.Fill = Brush(element.Color) ?? Brushes.White;
        shape.Stroke = stroke;
        shape.StrokeThickness = thickness;
        shape.HorizontalAlignment = HorizontalAlignment.Center;
        shape.VerticalAlignment = VerticalAlignment.Center;
        shape.Effect = ShadowOf(element.Shadow);
        holder.Children.Add(shape);
        return holder;
    }

    private static Effect? ShadowOf(ElementShadow? shadow) =>
        shadow is null || shadow.Opacity <= 0
            ? null
            : new DropShadowEffect
            {
                Color = Colors.Black,
                Direction = 315,
                Opacity = Math.Clamp(shadow.Opacity, 0, 1),
                ShadowDepth = Math.Max(0, shadow.Distance),
                BlurRadius = Math.Max(0, shadow.Blur),
            };

    /// <summary>
    /// A shadow and a stroke for a card or a code: the shadow is cast by
    /// <paramref name="ground"/> alone, so the words on it stay sharp.
    /// </summary>
    private static FrameworkElement Framed(FrameworkElement content, FrameworkElement? ground,
        double width, double height, ElementShadow? shadow, ElementBorder? border)
    {
        if (shadow is null && border is null)
            return content;

        var frame = new Grid { Width = width, Height = height };
        if (ground is not null && ShadowOf(shadow) is { } effect)
        {
            ground.Effect = effect;
            frame.Children.Add(ground);
        }

        frame.Children.Add(content);
        if (border is { Width: > 0 } && Brush(border.Color) is { } stroke)
            frame.Children.Add(new Rectangle { Stroke = stroke, StrokeThickness = border.Width });
        return frame;
    }
}
