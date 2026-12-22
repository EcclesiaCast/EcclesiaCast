using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Desktop.Platform;
using EcclesiaCast.Presentation.Services;
using Path = Avalonia.Controls.Shapes.Path;

namespace EcclesiaCast.Desktop.Controls;

/// <summary>
/// The ready designs of the name plates (<see cref="NamePlateDesign"/>), drawn
/// in units of the 1920×1080 canvas, as <c>NamePlateArt</c> of WPF: the same
/// pieces with the same measures and colours (<c>NamePlateArtParityTests</c>
/// reads the numbers of each design from WPF's source). The icons, the corner
/// shapes and the QR code come from <see cref="NamePlateGlyphs"/>, shared with
/// WPF's file by value.
/// </summary>
public static class NamePlateArt
{
    public static Control Build(NamePlate plate, NamePlateStyle style)
    {
        var p = new Painter(plate, style);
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

    /// <summary>
    /// The design as a transparent picture, for the stream page (as WPF's
    /// <c>SavePng</c>). It draws on the interface's own thread.
    /// </summary>
    public static void SavePng(NamePlate plate, NamePlateStyle style, string path)
    {
        var art = Build(plate, style);
        art.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        var size = new PixelSize(
            (int)Math.Ceiling(Math.Max(1, art.DesiredSize.Width)), (int)Math.Ceiling(Math.Max(1, art.DesiredSize.Height)));
        art.Arrange(new Rect(size.ToSize(1)));

        using var bitmap = new RenderTargetBitmap(size, new Vector(96, 96));
        bitmap.Render(art);
        bitmap.Save(path, PngBitmapEncoderOptions.Default);
    }

    private sealed class Painter(NamePlate plate, NamePlateStyle style)
    {
        private readonly string _name = Case(plate.Name, style.Uppercase);
        private readonly string _role = Case(plate.Role, style.Uppercase);
        private readonly string _tag = plate.Tag.Trim().Length > 0 ? plate.Tag.Trim() : style.DefaultTag;

        private static string Case(string text, bool upper) =>
            upper ? text.Trim().ToUpperInvariant() : text.Trim();

        // ── Los ocho diseños ─────────────────────────────────────

        /// <summary>Square (or round) picture, a gradient bar with the name and a strip with the role.</summary>
        public Control GradientPhoto()
        {
            var lines = Stack();
            lines.VerticalAlignment = VerticalAlignment.Bottom;
            if (_name.Length > 0)
                lines.Children.Add(Box(Gradient(), Name(), new Thickness(50, 6, 56, 10), minWidth: 620));
            if (_role.Length > 0)
                lines.Children.Add(Box(Back(), Role(FontWeight.SemiBold), new Thickness(50, 6, 56, 10),
                    minWidth: 420, top: lines.Children.Count > 0 ? 10 : 0));

            var row = Row();
            var photo = Photo(250, Color(style.AccentColor2));
            photo.Margin = new Thickness(0, 0, 12, 0);
            row.Children.Add(photo);
            row.Children.Add(lines);
            return Shadowed(row);
        }

        /// <summary>Two stepped blocks with big heavy letters.</summary>
        public Control Blocks()
        {
            var stack = Stack();
            var heavy = style.NameBold ? FontWeight.Black : FontWeight.Normal;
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
        public Control PhotoCard()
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
                Add(Role(FontWeight.Normal));
            if (_tag.Length > 0)
            {
                var tag = Box(Fill(style.AccentColor),
                    Text(_tag.ToUpperInvariant(), 28, Readable(style.AccentColor), FontWeight.SemiBold),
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
        public Control Event()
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
                var strip = Box(Back(), Role(FontWeight.SemiBold), new Thickness(150, 4, 46, 10));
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
        public Control Message()
        {
            var radius = style.CornerRadius;
            var words = Stack();
            words.VerticalAlignment = VerticalAlignment.Center;
            if (_tag.Length > 0)
                words.Children.Add(Text(Spaced(_tag.ToUpperInvariant()), 30, style.ExtraColor, FontWeight.Bold));
            if (_name.Length > 0)
                words.Children.Add(Name());
            if (_role.Length > 0)
            {
                var verse = Role(FontWeight.Normal);
                verse.FontStyle = FontStyle.Italic;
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
        public Control Song()
        {
            var words = Stack();
            words.VerticalAlignment = VerticalAlignment.Center;
            if (_name.Length > 0)
                words.Children.Add(Name());
            if (_role.Length > 0)
                words.Children.Add(Role(FontWeight.Normal));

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
        public Control Social()
        {
            var words = Stack();
            words.VerticalAlignment = VerticalAlignment.Center;
            if (_tag.Length > 0)
                words.Children.Add(Text(Spaced(_tag.ToUpperInvariant()), 34, style.AccentColor, FontWeight.Bold));
            if (_name.Length > 0)
                words.Children.Add(Name());
            if (_role.Length > 0)
                words.Children.Add(Role(FontWeight.Normal));

            var row = Row();
            row.Children.Add(words);
            if (Qr(plate.Link) is { } qr)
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
        public Control Elegant()
        {
            var words = Stack();
            words.VerticalAlignment = VerticalAlignment.Bottom;
            words.Margin = new Thickness(0, 0, 0, 80);
            void Add(Control element)
            {
                element.HorizontalAlignment = HorizontalAlignment.Center;
                if (element is TextBlock text)
                {
                    text.TextAlignment = TextAlignment.Center;
                    text.MaxWidth = 1700;
                    text.Effect = style.TextShadow ? Shadow(18, 0.9) : null;
                }

                words.Children.Add(element);
            }

            if (_name.Length > 0)
                Add(Name());

            var line = Color(style.AccentColor);
            var clear = Avalonia.Media.Color.FromArgb(0, line.R, line.G, line.B);
            Add(new Rectangle
            {
                Width = 520,
                Height = 4,
                Margin = new Thickness(0, 12, 0, 16),
                Fill = new LinearGradientBrush
                {
                    StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
                    EndPoint = new RelativePoint(1, 0, RelativeUnit.Relative),
                    GradientStops = [new GradientStop(clear, 0), new GradientStop(line, 0.5), new GradientStop(clear, 1)],
                },
            });
            if (_role.Length > 0)
                Add(Text(Spaced(_role.ToUpperInvariant()), style.RoleSize, style.RoleColor, FontWeight.SemiBold, RoleFont));

            var shade = Color(style.BackgroundColor);
            shade = Avalonia.Media.Color.FromArgb((byte)Math.Round(style.BackgroundOpacity * 2.55), shade.R, shade.G, shade.B);
            return new Grid
            {
                Width = 1920,
                MinHeight = 420,
                Background = new LinearGradientBrush
                {
                    StartPoint = new RelativePoint(0.5, 0, RelativeUnit.Relative),
                    EndPoint = new RelativePoint(0.5, 1, RelativeUnit.Relative),
                    GradientStops =
                    [
                        new GradientStop(Avalonia.Media.Color.FromArgb(0, shade.R, shade.G, shade.B), 0),
                        new GradientStop(shade, 1),
                    ],
                },
                Children = { words },
            };
        }

        // ── Las piezas ───────────────────────────────────────────

        private string RoleFont => style.RoleFontFamily.Length > 0 ? style.RoleFontFamily : style.FontFamily;

        private TextBlock Name() => Text(_name, style.NameSize, style.NameColor,
            style.NameBold ? FontWeight.Bold : FontWeight.Normal);

        private TextBlock Role(FontWeight weight) => Text(_role, style.RoleSize, style.RoleColor, weight, RoleFont);

        private TextBlock Text(string text, double size, string color, FontWeight weight, string? font = null)
        {
            var block = new TextBlock
            {
                Text = text,
                FontSize = size,
                Foreground = Fill(color),
                TextWrapping = TextWrapping.Wrap,
                MaxWidth = 1300,
            };

            // The face WPF draws for that family and weight (the font of this computer when it has none).
            AvaloniaFontCatalog.Current.Face(font ?? style.FontFamily, (int)weight, italic: false).ApplyTo(block);
            block.ClipToBounds = false;
            return block;
        }

        /// <summary>Capitals with air between them: WPF has no letter spacing.</summary>
        private static string Spaced(string text) => string.Join(' ', text.ToCharArray());

        private static StackPanel Stack() => new();

        private static StackPanel Row() => new() { Orientation = Orientation.Horizontal };

        private static Border Box(IBrush fill, Control child, Thickness padding, double radius = 0,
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

        private Control Shadowed(Control element)
        {
            if (style.TextShadow)
                element.Effect = Shadow(30, 0.6);
            return element;
        }

        private static DropShadowDirectionEffect Shadow(double blur, double opacity) =>
            new() { BlurRadius = blur, ShadowDepth = 3, Direction = 315, Opacity = opacity, Color = Colors.Black };

        private static Color Color(string hex) =>
            Avalonia.Media.Color.TryParse((hex ?? string.Empty).Trim(), out var color) ? color : Colors.Gray;

        private static SolidColorBrush Fill(string hex) => new(Color(hex));

        /// <summary>The box colour with the style's opacity.</summary>
        private SolidColorBrush Back()
        {
            var color = Color(style.BackgroundColor);
            return new SolidColorBrush(Avalonia.Media.Color.FromArgb(
                (byte)Math.Round(style.BackgroundOpacity * 2.55), color.R, color.G, color.B));
        }

        private LinearGradientBrush Gradient(bool diagonal = false) => new()
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(1, diagonal ? 1 : 0, RelativeUnit.Relative),
            GradientStops = [new GradientStop(Color(style.AccentColor), 0), new GradientStop(Color(style.AccentColor2), 1)],
        };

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
        private Grid Photo(double size, Color under, IBrush? ring = null, IBrush? fill = null, string? iconColor = null)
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
                // The picture at the height WPF decodes it (500), without keeping the file open.
                using var stream = File.OpenRead(plate.ImagePath!);
                return new ImageBrush(Bitmap.DecodeToHeight(stream, 500)) { Stretch = Stretch.UniformToFill };
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>A drawn figure, for a plate that has no picture yet.</summary>
        private static Control Person(double size, string color) => Drawing(size, color, NamePlateGlyphs.Person);

        /// <summary>The icon of the style, in one colour (the Christmas one has its own).</summary>
        private Control Mark(double size, string color) => Drawing(size, color, NamePlateGlyphs.Icon(style.Icon));

        private static Control Drawing(double size, string color, IReadOnlyList<NamePlateGlyphs.Shape> shapes)
        {
            var canvas = new Canvas { Width = 100, Height = 100 };
            foreach (var shape in shapes)
                canvas.Children.Add(new Path { Fill = Fill(shape.Color ?? color), Data = Geometry.Parse(shape.Path) });
            return new Viewbox { Width = size, Height = size, Child = canvas };
        }

        /// <summary>The corner shapes and dots of the photo card.</summary>
        private Canvas Decorations(double width)
        {
            var canvas = new Canvas { ClipToBounds = true };
            canvas.Children.Add(new Path { Fill = Fill(style.AccentColor), Data = Geometry.Parse(NamePlateGlyphs.CornerTopLeft) });

            var corner = new Path { Fill = Fill(style.AccentColor), Data = Geometry.Parse(NamePlateGlyphs.CornerBottomRight) };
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

        private static Control? Qr(string link)
        {
            if (NamePlateGlyphs.QrModules(link) is not { } modules)
                return null;

            var side = modules.GetLength(0);
            var shape = new GeometryGroup { FillRule = FillRule.NonZero };
            for (var y = 0; y < side; y++)
            for (var x = 0; x < side; x++)
                if (modules[y, x])
                    shape.Children.Add(new RectangleGeometry(new Rect(x, y, 1.02, 1.02)));

            // Always dark on white, whatever the card's colours: it has to scan.
            var canvas = new Canvas { Width = side, Height = side, Background = Brushes.White };
            canvas.Children.Add(new Path { Fill = Fill("#141821"), Data = shape });
            return new Viewbox { Width = 220, Height = 220, Child = canvas, VerticalAlignment = VerticalAlignment.Center };
        }
    }
}
