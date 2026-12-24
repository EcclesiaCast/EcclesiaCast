using System.Runtime.InteropServices;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.Threading;
using EcclesiaCast.Core.Capture;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Desktop.Controls;
using EcclesiaCast.Desktop.Platform;
using EcclesiaCast.Desktop.Services;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.Platform;
using Microsoft.Extensions.DependencyInjection;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>Projecting another program's window, with a pretend capture: no real window is touched.</summary>
[Collection("Programa")]
public sealed class WindowCaptureTests
{
    private const uint Red = 0xFFFF0000;
    private const uint Blue = 0xFF0000FF;

    private static readonly MediaItem Window = new()
    {
        Id = -3_000_000,
        Name = "Presentación",
        Path = "powerpnt.exe|Presentación",
        Type = MediaType.Window,
        Scaling = MediaScaling.Fit,
        Behavior = MediaBehavior.Foreground,
    };

    private static int Pixel(SlideDrawing drawing, int x, int y)
    {
        var pixels = Frames.Pixels(drawing.Capture());
        var i = (y * SlideDrawing.Width + x) * 4;
        return (pixels[i + 2] << 16) | (pixels[i + 1] << 8) | pixels[i];
    }

    [AvaloniaFact]
    public void The_window_is_drawn_on_the_output_goes_on_moving_and_leaves_with_the_capture()
    {
        var capture = new FakeCapture();
        _ = new WindowCaptureWriter(capture);
        var view = new ProjectedView { IsLiveOutput = true };
        using var drawing = new SlideDrawing(view);
        view.BackgroundMedia = Window;

        capture.Draw(Red);
        drawing.Settle();
        Assert.Equal(0xFF0000, Pixel(drawing, 960, 540));
        Assert.Equal(1, capture.Shown);

        capture.Draw(Blue);
        drawing.Settle();
        Assert.Equal(0x0000FF, Pixel(drawing, 960, 540));

        // Another size: the window was resized.
        capture.Draw(Red, 320, 320);
        drawing.Settle();
        Assert.Equal(320, ((Avalonia.Media.Imaging.Bitmap)WindowCaptureFeed.Source!).PixelSize.Width);
        Assert.Equal(0xFF0000, Pixel(drawing, 960, 540));
        Assert.Equal(0, Pixel(drawing, 3, 540));

        capture.Stop();
        drawing.Settle();
        Assert.Null(WindowCaptureFeed.Source);
        Assert.Equal(0, Pixel(drawing, 960, 540));
        view.BackgroundMedia = null;
    }

    [AvaloniaFact]
    public void A_picture_still_on_its_way_when_the_capture_stops_is_not_shown()
    {
        var capture = new FakeCapture();
        _ = new WindowCaptureWriter(capture);

        capture.Draw(Red);
        capture.Stop();
        Dispatcher.UIThread.RunJobs();

        Assert.Null(WindowCaptureFeed.Source);
    }

    [AvaloniaFact]
    public void The_list_offers_the_windows_and_says_what_was_chosen()
    {
        var capture = new FakeCapture();
        var picker = new WindowPickerWindow(capture, showCursor: true);
        var list = picker.FindControl<ListBox>("WindowList")!;
        var project = picker.FindControl<Button>("ProjectButton")!;
        Assert.False(project.IsEnabled);

        list.SelectedIndex = 0;
        Assert.True(project.IsEnabled);
        picker.FindControl<Button>("SaveButton")!.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

        Assert.NotNull(picker.Result);
        Assert.Equal(capture.Windows[0], picker.Result.Window);
        Assert.True(picker.Result.SaveToMedia);
        Assert.True(picker.Result.ShowCursor);

        var other = new WindowPickerWindow(capture, showCursor: false);
        other.FindControl<Button>("SystemPickerButton")!.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Assert.True(other.Result!.UseWindowsPicker);
        Assert.Null(other.Result.Window);
    }

    [AvaloniaFact]
    public void The_capture_is_there_only_where_the_system_brings_one()
    {
        var capture = new FakeCapture();
        var parts = new SystemParts { WindowCapture = () => capture };
        using var program = new ProgramTests.TestProgram(parts);

        Assert.True(new AvaloniaPlatformInfo(parts).IsAvailable(Feature.WindowCapture));
        Assert.False(new AvaloniaPlatformInfo().IsAvailable(Feature.WindowCapture));
        Assert.Same(capture, program.Services.GetRequiredService<Func<IWindowCapture>>()());
    }

    private sealed class FakeCapture : IWindowFrames
    {
        public event Action<WebFrame>? FrameReady;

        public event Action? PictureGone;

        public event EventHandler? Ended;

        public event EventHandler? MinimizedChanged;

        public IReadOnlyList<RawWindow> Windows { get; } = [new(10, 1, "powerpnt.exe", "Presentación")];

        public int Shown { get; private set; }

        public Func<nint> PickerOwner { private get; set; } = () => 0;

        public bool IsSupported => true;

        public bool IsRunning { get; private set; }

        public bool IsMinimized => false;

        public void Draw(uint colour, int width = 320, int height = 180)
        {
            IsRunning = true;
            var full = Fill(colour, width, height);
            var half = Fill(colour, width / 2, height / 2);
            try
            {
                FrameReady?.Invoke(new WebFrame(
                    new WebPixels(full, width * 4, width, height),
                    new WebPixels(half, width / 2 * 4, width / 2, height / 2)));
            }
            finally
            {
                Marshal.FreeHGlobal(full);
                Marshal.FreeHGlobal(half);
            }
        }

        private static nint Fill(uint colour, int width, int height)
        {
            var pixels = Enumerable.Repeat(unchecked((int)colour), width * height).ToArray();
            var memory = Marshal.AllocHGlobal(pixels.Length * 4);
            Marshal.Copy(pixels, 0, memory, pixels.Length);
            return memory;
        }

        public void FrameShown() => Shown++;

        public IReadOnlyList<RawWindow> ListWindows() => Windows;

        public Task<byte[]?> IconOfAsync(int processId) => Task.FromResult<byte[]?>(null);

        public bool Start(RawWindow window, bool showCursor, out string? error)
        {
            error = null;
            return IsRunning = true;
        }

        public Task<(string? Title, string? Error)> StartFromPickerAsync(bool showCursor) =>
            Task.FromResult<(string?, string?)>((null, null));

        public void Stop()
        {
            IsRunning = false;
            PictureGone?.Invoke();
        }

        public void Close() => Ended?.Invoke(this, EventArgs.Empty);

        public void Minimize() => MinimizedChanged?.Invoke(this, EventArgs.Empty);
    }
}
