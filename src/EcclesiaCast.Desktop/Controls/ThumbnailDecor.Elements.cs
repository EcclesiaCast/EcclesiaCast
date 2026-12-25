using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using EcclesiaCast.Core.Presentation;
using SkiaSharp;

namespace EcclesiaCast.Desktop.Controls;

/// <summary>
/// The pictures and shapes of a slide, and the shadow and stroke of cards and
/// codes: WPF's <c>SlideDecor.Elements.cs</c>, with its numbers.
/// </summary>
internal static partial class ThumbnailDecor
{
    /// <summary>A picture with a longer side than this is read smaller: no screen shows more.</summary>
    private const int MaxPictureSide = 3840;

    /// <summary>Beyond this (over 12000×12000) a picture is not read at all: it would take all the memory.</summary>
    private const long MaxPicturePixels = 150_000_000;

    private static readonly Dictionary<string, Bitmap?> Pictures = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>A picture of the images folder, read once; null when it is missing or unreadable.</summary>
    public static Bitmap? Picture(string? name)
    {
        if (SlideImages.PathOf(name) is not { } path)
            return null;

        lock (Pictures)
        {
            if (Pictures.TryGetValue(path, out var cached))
                return cached;

            Bitmap? picture = null;
            try
            {
                picture = Read(path);
            }
            catch (Exception ex)
            {
                Serilog.Log.Warning(ex, "No se pudo leer la imagen {Path}", path);
            }

            Pictures[path] = picture;
            return picture;
        }
    }

    /// <summary>The picture is read again from its file if it is asked for once more.</summary>
    public static void Forget(string name)
    {
        lock (Pictures)
            Pictures.Remove(System.IO.Path.Combine(SlideImages.Folder, name));
    }

    /// <summary>
    /// Whether a file is a picture that can be read, of a size that can be used;
    /// <paramref name="partial"/> when it ends before the picture does. Its size
    /// is read before anything else, so a huge one is refused without opening it.
    /// </summary>
    public static bool CanRead(string path, out bool partial)
    {
        partial = false;

        // By stream: a path with accents is not one Skia opens everywhere.
        using var stream = File.OpenRead(path);
        using var codec = SKCodec.Create(stream);
        if (codec is null || (long)codec.Info.Width * codec.Info.Height > MaxPicturePixels)
            return false;

        // One cut short is read as far as it goes. A JPG is checked at an eighth of its size.
        var size = codec.GetScaledDimensions(1f / 8);
        using var bitmap = new SKBitmap(codec.Info.WithSize(size.Width, size.Height));
        var result = codec.GetPixels(bitmap.Info, bitmap.GetPixels());
        partial = result == SKCodecResult.IncompleteInput;
        return partial || result == SKCodecResult.Success;
    }

    private static Bitmap Read(string path)
    {
        int width, height;
        using (var codec = SKCodec.Create(path) ?? throw new NotSupportedException("El archivo no es una imagen que se pueda leer."))
            (width, height) = (codec.Info.Width, codec.Info.Height);
        if ((long)width * height > MaxPicturePixels)
            throw new NotSupportedException($"La imagen es demasiado grande ({width}×{height}).");

        using var stream = File.OpenRead(path);
        return width >= height && width > MaxPictureSide ? Bitmap.DecodeToWidth(stream, MaxPictureSide)
            : height > MaxPictureSide ? Bitmap.DecodeToHeight(stream, MaxPictureSide)
            : new Bitmap(stream);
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
    public static Control Element(SlideElement element)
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
            var scale = Math.Min(width / picture.PixelSize.Width, height / picture.PixelSize.Height);
            var fitted = new Grid
            {
                Width = picture.PixelSize.Width * scale,
                Height = picture.PixelSize.Height * scale,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
            };
            var image = new Image { Source = picture, Stretch = Stretch.Fill, Effect = ShadowOf(element.Shadow) };
            RenderOptions.SetBitmapInterpolationMode(image, BitmapInterpolationMode.HighQuality);
            fitted.Children.Add(image);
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

    private static IEffect? ShadowOf(ElementShadow? shadow) =>
        shadow is null || shadow.Opacity <= 0
            ? null
            : Shadows.Cast(Math.Max(0, shadow.Distance), Math.Max(0, shadow.Blur), Math.Clamp(shadow.Opacity, 0, 1));

    /// <summary>
    /// A shadow and a stroke for a card or a code: the shadow is cast by
    /// <paramref name="ground"/> alone, so the words on it stay sharp.
    /// </summary>
    private static Control Framed(Control content, Control? ground,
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

    /// <summary>
    /// The pictures and shapes of a slide as a transparent PNG the size of the
    /// screen, drawn as the projector draws them, for the stream page (WPF's
    /// <c>SlideElementsPicture</c>). On the interface's own thread.
    /// </summary>
    public static byte[] ElementsPng(IReadOnlyList<SlideElement> elements, bool behind, SlideCanvas canvas)
    {
        var layer = new Canvas { Width = canvas.Width, Height = canvas.Height, ClipToBounds = true };
        AddElements(layer, elements, behind, canvas);
        var size = new Size(canvas.Width, canvas.Height);
        layer.Measure(size);
        layer.Arrange(new Rect(size));

        using var bitmap = new RenderTargetBitmap(new PixelSize((int)canvas.Width, (int)canvas.Height), new Vector(96, 96));
        bitmap.Render(layer);
        using var stream = new MemoryStream();
        bitmap.Save(stream, PngBitmapEncoderOptions.Default);
        return stream.ToArray();
    }
}
