using System.IO;
using System.IO.Compression;
using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Core.Logos;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Core.Themes;
using EcclesiaCast.Core.Ui;
using EcclesiaCast.Data.Persistence;

namespace EcclesiaCast.ScreenSamples;

/// <summary>
/// The sample data of the screens of design (batch 17): colours, themes, media
/// and logos. The two screen benches compile this same file. The themes and the
/// logos live in a real library made in a temporary folder, never in the
/// person's one.
/// </summary>
internal static class DesignSamples
{
    public const string PickedColor = "#2F63C9";

    /// <summary>
    /// Batch 28j: a carrusel of announcements that slides from one to the next
    /// in a second and a half, with its media a little darker.
    /// </summary>
    public static MediaTabRule CarouselRule { get; } = new(
        MediaTabMode.Foreground, false, false, MediaSlideshow.Sequential, 12, MediaTransition.Slide, 1500, -30);

    /// <summary>The settings with the colours «usados hace poco».</summary>
    public static ISettingsStore SettingsWithRecentColors()
    {
        var settings = new Settings();
        settings.Set(RecentColors.SettingKey, "#FFFFFF,#2F63C9,#C43B3B,#F4B942,#10141E");
        return settings;
    }

    public sealed class Settings : ISettingsStore
    {
        private readonly Dictionary<string, string> _values = [];

        public string? Get(string key) => _values.GetValueOrDefault(key);

        public void Set(string key, string value) => _values[key] = value;
    }

    /// <summary>An empty library of its own in a new temporary folder.</summary>
    public static (string Folder, string Database) NewLibrary()
    {
        var folder = Path.Combine(Path.GetTempPath(), "ecclesiacast-banco-diseno", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        var database = Path.Combine(folder, "ecclesiacast.db");
        using (var db = new AppDbContext(database))
            Microsoft.EntityFrameworkCore.RelationalDatabaseFacadeExtensions.Migrate(db.Database);
        return (folder, database);
    }

    /// <summary>The themes of the first start and one more, as a church may have them.</summary>
    public static (IThemeRepository Themes, ISettingsStore Settings, ISongRepository Songs) ThemeLibrary()
    {
        var (_, database) = NewLibrary();
        var themes = new ThemeRepository(database);
        var settings = new Settings();
        ThemeSeeder.EnsureDefaults(themes, settings);
        themes.Save(new SlideTheme
        {
            Name = "Azul de domingo",
            Kind = ThemeKind.Song,
            BackgroundColor = "#13294B",
            TextColor = "#F8E7B0",
            OutlineWidth = 4,
        });
        return (themes, settings, new SongRepository(database));
    }

    /// <summary>A song of the library, for the editor of one song's theme.</summary>
    public static Song ThemeSong(ISongRepository songs) =>
        songs.Save(new Song
        {
            Title = "Cuán grande es Él",
            Sections = LyricsParser.Parse("[Coro]\nMi corazón entona la canción\n¡Cuán grande es Él!"),
        });

    /// <summary>
    /// A picture of four parts in a 4:3 shape, written as a PNG: not the shape
    /// of the screen, so the framing and the borders can be seen.
    /// </summary>
    public static string Picture()
    {
        var path = Path.Combine(Path.GetTempPath(), "ecclesiacast-banco-diseno", "campo.png");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        if (!File.Exists(path))
            File.WriteAllBytes(path, Png(800, 600));
        return path;
    }

    public static MediaItem Image() => new()
    {
        Id = 1,
        Name = "Campo al amanecer",
        Type = MediaType.Image,
        Path = Picture(),
        ThumbnailPath = Picture(),
        Category = "Fondos",
        Scaling = MediaScaling.Fit,
        Behavior = MediaBehavior.Background,
        FillColor = "#1E3A5F",
    };

    public static MediaItem Video() => new()
    {
        Id = 2,
        Name = "Anuncio del campamento",
        Type = MediaType.Video,
        Path = Path.Combine(Path.GetTempPath(), "ecclesiacast-banco-diseno", "campamento.mp4"),
        ThumbnailPath = Picture(),
        Category = "Anuncios",
        Behavior = MediaBehavior.Foreground,
        EndBehavior = VideoEndBehavior.NextMedia,
        NextMediaId = 1,
        Muted = false,
        Volume = 80,
        TrimStart = 2.5,
        EventDate = new DateTime(2099, 3, 14),
        ArchiveAfterDays = 2,
    };

    public static IReadOnlyList<string> Categories { get; } = ["Fondos", "Anuncios", "YouTube"];

    public static IReadOnlyList<MediaItem> Library() => [Image(), Video()];

    /// <summary>Two logos in a library of their own: a picture one and a text one.</summary>
    public static ILogoRepository Logos(bool textFirst)
    {
        var (_, database) = NewLibrary();
        var logos = new LogoRepository(database);
        var picture = new Logo
        {
            Name = "General",
            Kind = LogoKind.Image,
            Path = Picture(),
            BackgroundColor = "#10141E",
            Order = textFirst ? 1 : 0,
        };
        var text = new Logo
        {
            Name = "Jóvenes",
            Kind = LogoKind.Text,
            Text = "Jóvenes\nViernes 20 h",
            Order = textFirst ? 0 : 1,
        };
        logos.Save(picture);
        logos.Save(text);
        return logos;
    }

    private static byte[] Png(int width, int height)
    {
        var raw = new MemoryStream();
        for (var y = 0; y < height; y++)
        {
            raw.WriteByte(0); // no filter
            for (var x = 0; x < width; x++)
            {
                var sky = y < height * 0.62;
                var left = x < width / 2;
                raw.WriteByte((byte)(sky ? 40 + 180 * y / height : left ? 40 : 90));
                raw.WriteByte((byte)(sky ? 80 + 120 * y / height : left ? 130 : 110));
                raw.WriteByte((byte)(sky ? 170 : 50));
            }
        }

        var packed = new MemoryStream();
        using (var zlib = new ZLibStream(packed, CompressionLevel.Optimal, leaveOpen: true))
            raw.WriteTo(zlib);

        var header = new MemoryStream();
        WriteBig(header, (uint)width);
        WriteBig(header, (uint)height);
        header.Write([8, 2, 0, 0, 0]);

        var png = new MemoryStream();
        png.Write([137, 80, 78, 71, 13, 10, 26, 10]);
        Chunk(png, "IHDR", header.ToArray());
        Chunk(png, "IDAT", packed.ToArray());
        Chunk(png, "IEND", []);
        return png.ToArray();
    }

    private static void Chunk(Stream png, string type, byte[] data)
    {
        WriteBig(png, (uint)data.Length);
        var body = type.Select(c => (byte)c).Concat(data).ToArray();
        png.Write(body);

        var crc = 0xFFFFFFFFu;
        foreach (var b in body)
        {
            crc ^= b;
            for (var i = 0; i < 8; i++)
                crc = (crc & 1) != 0 ? (crc >> 1) ^ 0xEDB88320u : crc >> 1;
        }

        WriteBig(png, ~crc);
    }

    private static void WriteBig(Stream stream, uint value) =>
        stream.Write([(byte)(value >> 24), (byte)(value >> 16), (byte)(value >> 8), (byte)value]);
}
