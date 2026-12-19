using System.Diagnostics;
using Avalonia.Headless.XUnit;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using EcclesiaCast.Desktop.Platform;
using EcclesiaCast.Desktop.Services;
using EcclesiaCast.Presentation.Platform;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>
/// The video of a Pixabay result, with LibVLC for real: the test pattern read
/// by its address. Skipped where LibVLC cannot be loaded.
/// </summary>
public sealed class WebVideoPreviewTests
{
    [AvaloniaFact]
    public void The_video_under_the_pointer_gives_new_pictures_and_stopping_takes_it_away()
    {
        if (VideoEngineForTests.Engine is not { } engine)
        {
            Assert.Skip("LibVLC no se pudo cargar en esta máquina: la prueba con VLC de verdad no corre acá.");
            return;
        }

        var before = PlatformServices.Video;
        PlatformServices.Video = new VideoEngine(engine);
        var preview = new WebVideoPreview();
        try
        {
            var shown = new List<Bitmap?>();
            preview.Start(new Uri(VideoEngineForTests.TestVideo).AbsoluteUri, shown.Add);

            var clock = Stopwatch.StartNew();
            while (shown.Count < 3 && clock.Elapsed < TimeSpan.FromSeconds(20))
            {
                Dispatcher.UIThread.RunJobs();
                Thread.Sleep(5);
            }

            Assert.True(shown.Count >= 3, "No llegaron cuadros del video en 20 segundos.");
            // A new picture each time, or the card would not be drawn again.
            Assert.NotSame(shown[0], shown[1]);

            preview.Stop();
            Assert.Null(shown[^1]);
            // Their memory goes back at once, not when .NET gets to it.
            Assert.All(shown.OfType<Bitmap>(), picture => Assert.ThrowsAny<Exception>(() => picture.PixelSize));
        }
        finally
        {
            preview.Stop();
            PlatformServices.Video = before;
        }
    }
}
