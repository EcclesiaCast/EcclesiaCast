using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using EcclesiaCast.Core.Presentation;
using QRCoder;
using Serilog;
using Path = System.Windows.Shapes.Path;

namespace EcclesiaCast.App.Controls;

/// <summary>
/// The ready designs of the name plates (<see cref="NamePlateDesign"/>), drawn
/// in units of the 1920×1080 canvas. The same drawing goes to the screens and,
/// as a picture, to the stream page, so they cannot look different. The ones
/// that go from side to side take the width of the screen's canvas (an LED
/// screen may be wider or narrower than 16:9).
/// </summary>
public static class NamePlateArt
{
    /// <param name="canvasWidth">The width of the canvas the plate goes on: 1920 on a 16:9 screen and on the stream.</param>
    public static FrameworkElement Build(NamePlate plate, NamePlateStyle style, double canvasWidth = 1920)
    {
        var p = new Painter(plate, style, canvasWidth);
        var art = style.Design switch
        {
            NamePlateDesign.Blocks => p.Blocks(),
            NamePlateDesign.PhotoCard => p.PhotoCard(),
            NamePlateDesign.Event => p.Event(),
            NamePlateDesign.Message => p.Message(),
            NamePlateDesign.Song => p.Song(),
            NamePlateDesign.Social => p.Social(),
            NamePlateDesign.Elegant => p.Elegant(),
            _ => p.GradientPhoto(),
        };
        art.HorizontalAlignment = HorizontalAlignment.Left;
        art.VerticalAlignment = VerticalAlignment.Bottom;
        return art;
    }

    /// <summary>The design as a transparent picture, for the stream page.</summary>
    /// <param name="canvasWidth">The width of the stream's canvas: 1920 horizontal, 1080 vertical (tanda T).</param>
    public static void SavePng(NamePlate plate, NamePlateStyle style, string path, double canvasWidth = 1920)
    {
        var art = Build(plate, style, canvasWidth);
        art.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        var size = new Size(Math.Ceiling(Math.Max(1, art.DesiredSize.Width)), Math.Ceiling(Math.Max(1, art.DesiredSize.Height)));
        art.Arrange(new Rect(size));
        art.UpdateLayout();

        var bitmap = new RenderTargetBitmap((int)size.Width, (int)size.Height, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(art);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var file = File.Create(path);
        encoder.Save(file);
    }

    private sealed class Painter(NamePlate plate, NamePlateStyle style, double canvasWidth)
    {
        private readonly string _name = Case(plate.Name, style.Uppercase);
        private readonly string _role = Case(plate.Role, style.Uppercase);
        private readonly string _tag = plate.Tag.Trim().Length > 0 ? plate.Tag.Trim() : style.DefaultTag;

        private static string Case(string text, bool upper) =>
            upper ? text.Trim().ToUpperInvariant() : text.Trim();

        // ── Los ocho diseños ─────────────────────────────────────

        /// <summary>Square (or round) picture, a gradient bar with the name and a strip with the role.</summary>
        public FrameworkElement GradientPhoto()
        {
            var lines = Stack();
            lines.VerticalAlignment = VerticalAlignment.Bottom;
            if (_name.Length > 0)
                lines.Children.Add(Box(Gradient(), Name(), new Thickness(50, 6, 56, 10), minWidth: 620));
            if (_role.Length > 0)
                lines.Children.Add(Box(Back(), Role(FontWeights.SemiBold), new Thickness(50, 6, 56, 10),
                    minWidth: 420, top: lines.Children.Count > 0 ? 10 : 0));

            var row = Row();
            var photo = Photo(250, Color(style.AccentColor2));
            photo.Margin = new Thickness(0, 0, 12, 0);
            row.Children.Add(photo);
            row.Children.Add(lines);
            return Shadowed(row);
        }

        /// <summary>Two stepped blocks with big heavy letters.</summary>
        public FrameworkElement Blocks()
        {
            var stack = Stack();
            var heavy = style.NameBold ? FontWeights.Black : FontWeights.Normal;
            if (_name.Length > 0)
                stack.Children.Add(Box(Fill(style.AccentColor), Text(_name, style.NameSize, style.NameColor, heavy),
                    new Thickness(48, 4, 48, 12), style.CornerRadius));
            if (_role.Length > 0)
                stack.Children.Add(Box(Fill(style.AccentColor2),
                    Text(_role, style.RoleSize, style.RoleColor, heavy, RoleFont),
                    new Thickness(48, 2, 48, 10), style.CornerRadius, top: stack.Children.Count > 0 ? 14 : 0));
            return Shadowed(stack);
        }

        /// <summary>A light card with the picture showing over its top edge.</summary>
        public FrameworkElement PhotoCard()
        {
            const double photoSize = 200;
            var width = style.Width > 0 ? style.Width : 780;

            var words = Stack();
            words.Margin = new Thickness(50, 108, 50, 30);
            void Add(TextBlock text)
            {
                text.TextAlignment = TextAlignment.Center;
                text.HorizontalAlignment = HorizontalAlignment.Center;
                words.Children.Add(text);
            }

            if (_name.Length > 0)
                Add(Name());
            if (_role.Length > 0)
                Add(Role(FontWeights.Normal));
            if (_tag.Length > 0)
            {
                var tag = Box(Fill(style.AccentColor),
                    Text(_tag.ToUpperInvariant(), 28, Readable(style.AccentColor), FontWeights.SemiBold),
                    new Thickness(30, 4, 30, 6), 40, top: 10);
                tag.HorizontalAlignment = HorizontalAlignment.Center;
                words.Children.Add(tag);
            }

            var card = new Grid { Width = width, MinHeight = 250 };
            var shape = new Border { Background = Back(), CornerRadius = new CornerRadius(style.CornerRadius) };
            card.Children.Add(shape);
            if (style.Decorations)
                card.Children.Add(Decorations(width));
            card.Children.Add(words);
            // The corner shapes stay inside the rounded card.
            card.SizeChanged += (_, e) => card.Clip = new RectangleGeometry(
                new Rect(e.NewSize), style.CornerRadius, style.CornerRadius);

            var whole = new Grid();
            card.Margin = new Thickness(0, photoSize / 2, 0, 0);
            whole.Children.Add(card);
            var photo = Photo(photoSize, Color(style.AccentColor2), ring: Fill(style.BackgroundColor));
            photo.HorizontalAlignment = HorizontalAlignment.Center;
            photo.VerticalAlignment = VerticalAlignment.Top;
            whole.Children.Add(photo);
            return Shadowed(whole);
        }

        /// <summary>A circle with an icon, a bar with the event and a strip with the day and time.</summary>
        public FrameworkElement Event()
        {
            const double circle = 240;
            var radius = style.CornerRadius;
            var lines = Stack();
            lines.Margin = new Thickness(110, 0, 0, 0);
            lines.VerticalAlignment = VerticalAlignment.Center;
            if (_name.Length > 0)
            {
                var bar = Box(Gradient(), Name(), new Thickness(150, 10, 70, 16), minWidth: 720);
                bar.CornerRadius = new CornerRadius(0, radius, radius, 0);
                lines.Children.Add(bar);
            }

            if (_role.Length > 0)
            {
                var strip = Box(Back(), Role(FontWeights.SemiBold), new Thickness(150, 4, 46, 10));
                strip.CornerRadius = new CornerRadius(0, 0, radius * 0.75, 0);
                lines.Children.Add(strip);
            }

            var grid = new Grid { MinHeight = circle };
            grid.Children.Add(lines);
            var mark = Photo(circle, Color(style.ExtraColor), iconColor: style.AccentColor);
            mark.HorizontalAlignment = HorizontalAlignment.Left;
            mark.VerticalAlignment = VerticalAlignment.Center;
            grid.Children.Add(mark);
            return Shadowed(grid);
        }

        /// <summary>The sermon: a coloured square with a book, its title and the verse.</summary>
        public FrameworkElement Message()
        {
            var radius = style.CornerRadius;
            var words = Stack();
            words.VerticalAlignment = VerticalAlignment.Center;
            if (_tag.Length > 0)
                words.Children.Add(Text(Spaced(_tag.ToUpperInvariant()), 30, style.ExtraColor, FontWeights.Bold));
            if (_name.Length > 0)
                words.Children.Add(Name());
            if (_role.Length > 0)
            {
                var verse = Role(FontWeights.Normal);
                verse.FontStyle = FontStyles.Italic;
                words.Children.Add(verse);
            }

            var side = new Border
            {
                Width = 200,
                CornerRadius = new CornerRadius(radius, 0, 0, radius),
                Background = Fill(style.AccentColor),
                Child = Mark(120, Readable(style.AccentColor)),
            };
            var panel = new Border
            {
                MinWidth = 780,
                MinHeight = 220,
                CornerRadius = new CornerRadius(0, radius, radius, 0),
                Background = Back(),
                Padding = new Thickness(56, 22, 66, 26),
                Child = words,
            };

            var row = Row();
            row.Children.Add(side);
            row.Children.Add(panel);
            return Shadowed(row);
        }

        /// <summary>A pill with a music circle, the song and who sings it.</summary>
        public FrameworkElement Song()
        {
            var words = Stack();
            words.VerticalAlignment = VerticalAlignment.Center;
            if (_name.Length > 0)
                words.Children.Add(Name());
            if (_role.Length > 0)
                words.Children.Add(Role(FontWeights.Normal));

            var pill = new Border
            {
                MinWidth = 760,
                MinHeight = 180,
                CornerRadius = new CornerRadius(90),
                Background = Back(),
                BorderBrush = Fill(style.AccentColor),
                BorderThickness = new Thickness(3),
                Padding = new Thickness(210, 18, 80, 22),
                Child = words,
            };

            var grid = new Grid();
            grid.Children.Add(pill);
            var circle = Photo(150, Color(style.AccentColor), fill: Gradient(diagonal: true), iconColor: "#FFFFFF");
            circle.HorizontalAlignment = HorizontalAlignment.Left;
            circle.VerticalAlignment = VerticalAlignment.Center;
            circle.Margin = new Thickness(16, 0, 0, 0);
            grid.Children.Add(circle);
            return Shadowed(grid);
        }

        /// <summary>«Seguinos», the account and a QR code of the link.</summary>
        public FrameworkElement Social()
        {
            var words = Stack();
            words.VerticalAlignment = VerticalAlignment.Center;
            if (_tag.Length > 0)
                words.Children.Add(Text(Spaced(_tag.ToUpperInvariant()), 34, style.AccentColor, FontWeights.Bold));
            if (_name.Length > 0)
                words.Children.Add(Name());
            if (_role.Length > 0)
                words.Children.Add(Role(FontWeights.Normal));

            var row = Row();
            row.Children.Add(words);
            if (Qr(plate.QrLink) is { } qr)
            {
                qr.Margin = new Thickness(46, 0, 0, 0);
                row.Children.Add(qr);
            }

            return Shadowed(new Border
            {
                MinHeight = 260,
                CornerRadius = new CornerRadius(style.CornerRadius),
                Background = Back(),
                BorderBrush = Fill(style.AccentColor),
                BorderThickness = new Thickness(18, 0, 0, 0),
                Padding = new Thickness(56, 30, 30, 30),
                Child = row,
            });
        }

        /// <summary>No box: the name, a thin line and the role over a soft shade at the bottom.</summary>
        public FrameworkElement Elegant()
        {
            var words = Stack();
            words.VerticalAlignment = VerticalAlignment.Bottom;
            words.Margin = new Thickness(0, 0, 0, 80);
            void Add(FrameworkElement element)
            {
                element.HorizontalAlignment = HorizontalAlignment.Center;
                if (element is TextBlock text)
                {
                    text.TextAlignment = TextAlignment.Center;
                    text.MaxWidth = canvasWidth - 220;
                    text.Effect = style.TextShadow ? Shadow(18, 0.9) : null;
                }

                words.Children.Add(element);
            }

            if (_name.Length > 0)
                Add(Name());

            var line = Color(style.AccentColor);
            var clear = System.Windows.Media.Color.FromArgb(0, line.R, line.G, line.B);
            Add(new Rectangle
            {
                Width = 520,
                Height = 4,
                Margin = new Thickness(0, 12, 0, 16),
                Fill = new LinearGradientBrush(
                    [new GradientStop(clear, 0), new GradientStop(line, 0.5), new GradientStop(clear, 1)],
                    new Point(0, 0), new Point(1, 0)),
            });
            if (_role.Length > 0)
                Add(Text(Spaced(_role.ToUpperInvariant()), style.RoleSize, style.RoleColor, FontWeights.SemiBold, RoleFont));

            var shade = Color(style.BackgroundColor);
            shade.A = (byte)Math.Round(style.BackgroundOpacity * 2.55);
            return new Grid
            {
                Width = canvasWidth,
                MinHeight = 420,
                Background = new LinearGradientBrush(
                    System.Windows.Media.Color.FromArgb(0, shade.R, shade.G, shade.B), shade, 90),
                Children = { words },
            };
        }

        // ── Las piezas ───────────────────────────────────────────

        private string RoleFont => style.RoleFontFamily.Length > 0 ? style.RoleFontFamily : style.FontFamily;

        private TextBlock Name() => Text(_name, style.NameSize, style.NameColor,
            style.NameBold ? FontWeights.Bold : FontWeights.Normal);

        private TextBlock Role(FontWeight weight) => Text(_role, style.RoleSize, style.RoleColor, weight, RoleFont);

        private TextBlock Text(string text, double size, string color, FontWeight weight, string? font = null) => new()
        {
            Text = text,
            FontFamily = new FontFamily(font ?? style.FontFamily),
            FontSize = size,
            FontWeight = weight,
            Foreground = Fill(color),
            TextWrapping = TextWrapping.Wrap,
            MaxWidth = 1300,
        };

        /// <summary>Capitals with air between them: WPF has no letter spacing.</summary>
        private static string Spaced(string text) => string.Join(' ', text.ToCharArray());

        private static StackPanel Stack() => new();

        private static StackPanel Row() => new() { Orientation = Orientation.Horizontal };

        private static Border Box(Brush fill, UIElement child, Thickness padding, double radius = 0,
            double minWidth = 0, double top = 0) => new()
        {
            Background = fill,
            Child = child,
            Padding = padding,
            CornerRadius = new CornerRadius(radius),
            MinWidth = minWidth,
            Margin = new Thickness(0, top, 0, 0),
            HorizontalAlignment = HorizontalAlignment.Left,
        };

        private FrameworkElement Shadowed(FrameworkElement element)
        {
            if (style.TextShadow)
                element.Effect = Shadow(30, 0.6);
            return element;
        }

        private static DropShadowEffect Shadow(double blur, double opacity) =>
            new() { BlurRadius = blur, ShadowDepth = 3, Opacity = opacity, Color = Colors.Black };

        private static Color Color(string hex)
        {
            try
            {
                return (Color)ColorConverter.ConvertFromString(hex);
            }
            catch (FormatException)
            {
                return Colors.Gray;
            }
        }

        private static SolidColorBrush Fill(string hex) => new(Color(hex));

        /// <summary>The box colour with the style's opacity.</summary>
        private SolidColorBrush Back()
        {
            var color = Color(style.BackgroundColor);
            color.A = (byte)Math.Round(style.BackgroundOpacity * 2.55);
            return new SolidColorBrush(color);
        }

        private LinearGradientBrush Gradient(bool diagonal = false) => new(
            Color(style.AccentColor), Color(style.AccentColor2), new Point(0, 0), new Point(1, diagonal ? 1 : 0));

        /// <summary>White or near black, whichever reads over that colour.</summary>
        private static string Readable(string hex)
        {
            var c = Color(hex);
            return (0.299 * c.R) + (0.587 * c.G) + (0.114 * c.B) > 165 ? "#141821" : "#FFFFFF";
        }

        /// <summary>
        /// The plate's picture in a square or a circle; without one, the style's
        /// icon over <paramref name="under"/>. A video is not carried by these designs.
        /// </summary>
        private Grid Photo(double size, Color under, Brush? ring = null, Brush? fill = null, string? iconColor = null)
        {
            var radius = style.RoundPhoto ? size / 2 : Math.Min(style.CornerRadius, size / 2);
            var picture = Picture();
            var face = new Border
            {
                CornerRadius = new CornerRadius(radius),
                Background = picture is not null ? picture : fill ?? new SolidColorBrush(under),
            };

            var grid = new Grid { Width = size, Height = size, Clip = new RectangleGeometry(new Rect(0, 0, size, size), radius, radius) };
            grid.Children.Add(face);
            if (picture is null)
            {
                var color = iconColor ?? Readable($"#{under.R:X2}{under.G:X2}{under.B:X2}");
                grid.Children.Add(style.Icon == NamePlateIcon.None ? Person(size, color) : Mark(size * 0.66, color));
            }

            if (ring is not null)
                grid.Children.Add(new Border
                {
                    CornerRadius = new CornerRadius(radius),
                    BorderBrush = ring,
                    BorderThickness = new Thickness(10),
                });
            return grid;
        }

        private ImageBrush? Picture()
        {
            if (!plate.HasImage || plate.ImageIsVideo || !File.Exists(plate.ImagePath))
                return null;

            try
            {
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.CacheOption = BitmapCacheOption.OnLoad; // the file is not kept open
                bitmap.DecodePixelHeight = 500;
                bitmap.UriSource = new Uri(plate.ImagePath!);
                bitmap.EndInit();
                bitmap.Freeze();
                return new ImageBrush(bitmap) { Stretch = Stretch.UniformToFill };
            }
            catch (Exception ex)
            {
                Log.Warning(ex, "No se pudo mostrar la imagen de la placa {Path}", plate.ImagePath);
                return null;
            }
        }

        /// <summary>A drawn figure, for a plate that has no picture yet.</summary>
        private static FrameworkElement Person(double size, string color) =>
            Drawing(size, (color, "F1 M50,21 a19,19 0 1 1 -0.1,0 z M14,100 C16,72 32,63 50,63 C68,63 84,72 86,100 z"));

        /// <summary>The icon of the style, in one colour (the Christmas one has its own).</summary>
        private FrameworkElement Mark(double size, string color) => style.Icon switch
        {
            NamePlateIcon.Music => Drawing(size, (color,
                "F1 M36,22 L82,12 V68 A13,11 0 1 1 75,58 V30 L43,37 V78 A13,11 0 1 1 36,68 Z")),
            NamePlateIcon.Christmas => Drawing(size,
                ("#1F7A46", "F1 M50,8 C30,14 20,30 22,44 C36,42 46,32 50,8 Z M50,8 C70,14 80,30 78,44 C64,42 54,32 50,8 Z"),
                ("#C62E3B", "F1 M43,27 a6,6 0 1 1 -0.1,0 z M57,27 a6,6 0 1 1 -0.1,0 z M50,37 a6,6 0 1 1 -0.1,0 z"),
                ("#A77A14", "M45,50 H55 V60 H45 Z"),
                ("#E0AC2B", "M50,55 a19,19 0 1 1 -0.1,0 z")),
            NamePlateIcon.Cross => Drawing(size, (color, "M43,10 H57 V30 H78 V44 H57 V90 H43 V44 H22 V30 H43 Z")),
            NamePlateIcon.Heart => Drawing(size, (color,
                "M50,86 C20,66 10,48 12,34 C16,14 40,12 50,30 C60,12 84,14 88,34 C90,48 80,66 50,86 Z")),
            NamePlateIcon.Star => Drawing(size, (color,
                "M50,8 L61,37 L92,39 L68,58 L76,89 L50,72 L24,89 L32,58 L8,39 L39,37 Z")),
            NamePlateIcon.Calendar => Drawing(size, (color,
                "F0 M14,20 H28 V10 H38 V20 H62 V10 H72 V20 H86 V88 H14 Z M22,42 V80 H78 V42 Z M32,52 H46 V66 H32 Z")),
            _ => Drawing(size, (color,
                "F0 M50,28 C38,19 22,19 8,24 V82 C22,77 38,77 50,86 C62,77 78,77 92,82 V24 C78,19 62,19 50,28 Z "
                + "M16,30 C27,27 38,29 46,35 V74 C37,70 27,69 16,72 Z M54,35 C62,29 73,27 84,30 V72 C73,69 63,70 54,74 Z")),
        };

        private static FrameworkElement Drawing(double size, params (string Color, string Path)[] shapes)
        {
            var canvas = new Canvas { Width = 100, Height = 100 };
            foreach (var (color, path) in shapes)
                canvas.Children.Add(new Path { Fill = Fill(color), Data = Geometry.Parse(path) });
            return new Viewbox { Width = size, Height = size, Child = canvas };
        }

        /// <summary>The corner shapes and dots of the photo card.</summary>
        private Canvas Decorations(double width)
        {
            var canvas = new Canvas { ClipToBounds = true };
            canvas.Children.Add(new Path { Fill = Fill(style.AccentColor), Data = Geometry.Parse("M0,0 H170 C150,70 70,110 0,112 Z") });

            var corner = new Path { Fill = Fill(style.AccentColor), Data = Geometry.Parse("M180,116 H0 C14,40 100,-12 180,0 Z") };
            Canvas.SetRight(corner, 0);
            Canvas.SetBottom(corner, 0);
            corner.Width = 180;
            corner.Height = 116;
            canvas.Children.Add(corner);

            void Dot(double x, double y, double size, bool fromBottom)
            {
                var dot = new Ellipse { Width = size, Height = size, Fill = Fill(style.AccentColor2) };
                Canvas.SetLeft(dot, x);
                if (fromBottom)
                    Canvas.SetBottom(dot, y);
                else
                    Canvas.SetTop(dot, y);
                canvas.Children.Add(dot);
            }

            Dot(width - 82, 42, 28, false);
            Dot(width - 42, 88, 16, false);
            Dot(52, 54, 20, true);
            Dot(92, 32, 12, true);
            return canvas;
        }

        private static FrameworkElement? Qr(string link)
        {
            if (string.IsNullOrWhiteSpace(link))
                return null;

            try
            {
                using var generator = new QRCodeGenerator();
                using var data = generator.CreateQrCode(link.Trim(), QRCodeGenerator.ECCLevel.M);
                var modules = data.ModuleMatrix;
                var shape = new GeometryGroup();
                for (var y = 0; y < modules.Count; y++)
                for (var x = 0; x < modules.Count; x++)
                    if (modules[y][x])
                        shape.Children.Add(new RectangleGeometry(new Rect(x, y, 1.02, 1.02)));

                // Always dark on white, whatever the card's colours: it has to scan.
                var side = modules.Count;
                var canvas = new Canvas { Width = side, Height = side, Background = Brushes.White };
                shape.FillRule = FillRule.Nonzero;
                canvas.Children.Add(new Path { Fill = Fill("#141821"), Data = shape });
                return new Viewbox { Width = 220, Height = 220, Child = canvas, VerticalAlignment = VerticalAlignment.Center };
            }
            catch (Exception ex)
            {
                Log.Warning(ex, "No se pudo armar el código QR de la placa");
                return null;
            }
        }
    }
}
