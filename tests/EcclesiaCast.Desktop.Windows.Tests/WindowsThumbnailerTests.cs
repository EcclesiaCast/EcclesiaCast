using System.Buffers.Binary;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Platform.Windows;
using EcclesiaCast.Presentation.Platform;

namespace EcclesiaCast.Desktop.Windows.Tests;

/// <summary>The posters Windows draws, in a folder of the test's own.</summary>
public sealed class WindowsThumbnailerTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "ecclesiacast-posters-" + Guid.NewGuid().ToString("N"));

    public WindowsThumbnailerTests() => Directory.CreateDirectory(_folder);

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public void A_picture_gets_a_poster_of_its_own_shape()
    {
        var thumbnailer = new WindowsThumbnailer(new Paths(_folder));
        var source = Path.Combine(_folder, "alta.bmp");
        File.WriteAllBytes(source, Bitmap(600, 900));

        var poster = thumbnailer.Create(source, MediaType.Image, videoEngine: null);

        Assert.Equal(thumbnailer.Directory, Path.GetDirectoryName(poster));
        var (width, height) = PosterSize.For(600, 900);
        var png = File.ReadAllBytes(poster!);
        Assert.Equal(width, BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(16)));
        Assert.Equal(height, BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(20)));

        thumbnailer.Delete(source);
        Assert.True(File.Exists(source));
        thumbnailer.Delete(poster);
        Assert.False(File.Exists(poster));
    }

    [Fact]
    public void A_picture_that_cannot_be_read_stands_for_itself()
    {
        var source = Path.Combine(_folder, "rota.png");
        File.WriteAllText(source, "no es una imagen");

        var poster = new WindowsThumbnailer(new Paths(_folder)).Create(source, MediaType.Image, videoEngine: null);

        Assert.Equal(source, poster);
    }

    /// <summary>A plain 24-bit bitmap, black.</summary>
    private static byte[] Bitmap(int width, int height)
    {
        var row = (width * 3 + 3) & ~3;
        var file = new byte[54 + row * height];
        "BM"u8.CopyTo(file);
        BinaryPrimitives.WriteInt32LittleEndian(file.AsSpan(2), file.Length);
        BinaryPrimitives.WriteInt32LittleEndian(file.AsSpan(10), 54);
        BinaryPrimitives.WriteInt32LittleEndian(file.AsSpan(14), 40);
        BinaryPrimitives.WriteInt32LittleEndian(file.AsSpan(18), width);
        BinaryPrimitives.WriteInt32LittleEndian(file.AsSpan(22), height);
        BinaryPrimitives.WriteInt16LittleEndian(file.AsSpan(26), 1);
        BinaryPrimitives.WriteInt16LittleEndian(file.AsSpan(28), 24);
        return file;
    }

    private sealed class Paths(string folder) : IPlatformPaths
    {
        public string DataFolder => folder;
        public string DownloadsFolder => folder;
        public string MusicFolder => folder;
        public string AudioCacheFolder => folder;
        public string ToolsFolder => folder;
        public string ModelsFolder => folder;
        public string LightCopiesFolder => folder;
        public string BundledFolder => folder;
        public string SoftouchFolder => folder;
        public IReadOnlyList<string> DocumentFolders => [folder];
    }
}
