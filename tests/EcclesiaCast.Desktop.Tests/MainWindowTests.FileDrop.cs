using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Input.Raw;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Desktop.Controls;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.ScreenSamples;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>
/// Files dropped from the Finder (batch 22b, point 10), simulated in memory:
/// on the media bar and on the list of audios. How a real Finder drags is
/// seen on a Mac.
/// </summary>
public sealed partial class MainWindowTests
{
    /// <summary>Files of this computer, as the Finder hands them over in a drop.</summary>
    private static DataTransfer FilesFromFinder(OpenWindow open, params string[] paths)
    {
        var data = new DataTransfer();
        foreach (var path in paths)
        {
            var file = open.Window.StorageProvider.TryGetFileFromPathAsync(path).GetAwaiter().GetResult()
                ?? throw new InvalidOperationException("No storage file for " + path);
            data.Add(DataTransferItem.CreateFile(file));
        }

        return data;
    }

    private sealed class TempFiles : IDisposable
    {
        public string Folder { get; } = Path.Combine(Path.GetTempPath(), "ec-drop-" + Guid.NewGuid().ToString("N"));

        public string Make(string name)
        {
            Directory.CreateDirectory(Folder);
            var path = Path.Combine(Folder, name);
            File.WriteAllBytes(path, [0]);
            return path;
        }

        public void Dispose()
        {
            try
            {
                Directory.Delete(Folder, recursive: true);
            }
            catch (IOException)
            {
            }
        }
    }

    /// <summary>What the window answers while the files are over a point: copy or the «no» pointer.</summary>
    private static DragDropEffects DragOver(OpenWindow open, Point at, IDataTransfer data)
    {
        var answer = DragDropEffects.None;
        EventHandler<DragEventArgs> read = (_, e) => answer = e.DragEffects;
        open.Window.AddHandler(DragDrop.DragOverEvent, read, RoutingStrategies.Bubble, handledEventsToo: true);
        open.Window.DragDrop(at, RawDragEventType.DragEnter, data, DragDropEffects.Copy, RawInputModifiers.None);
        open.Window.DragDrop(at, RawDragEventType.DragOver, data, DragDropEffects.Copy, RawInputModifiers.None);
        open.Window.RemoveHandler(DragDrop.DragOverEvent, read);
        return answer;
    }

    private static void Drop(OpenWindow open, Point at, IDataTransfer data)
    {
        open.Window.DragDrop(at, RawDragEventType.Drop, data, DragDropEffects.Copy, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaFact]
    public void Audios_dropped_from_the_Finder_go_into_the_list()
    {
        using var files = new TempFiles();
        var song = files.Make("Alabanza.mp3");
        using var open = WithMusic(mac: true);
        var list = InMusic<ListBox>(open, "AudioList");
        var at = Middle(open, list);
        var data = FilesFromFinder(open, song);
        var before = open.Vm.AudioTracks.Count;

        Assert.Equal(DragDropEffects.Copy, DragOver(open, at, data));
        Drop(open, at, data);

        Assert.Equal(before + 1, open.Vm.AudioTracks.Count);
        Assert.Contains(open.Vm.AudioTracks, t => t.Path == song);
    }

    [AvaloniaFact]
    public void A_file_that_is_not_an_audio_is_not_taken_by_the_list()
    {
        using var files = new TempFiles();
        var picture = files.Make("foto.png");
        using var open = WithMusic(mac: true);
        var at = Middle(open, InMusic<ListBox>(open, "AudioList"));
        var data = FilesFromFinder(open, picture);
        var before = open.Vm.AudioTracks.Count;

        Assert.Equal(DragDropEffects.None, DragOver(open, at, data));
        Drop(open, at, data);

        Assert.Equal(before, open.Vm.AudioTracks.Count);
    }

    [AvaloniaFact]
    public void Files_dropped_on_the_media_bar_light_its_border_and_are_brought_in_after_the_drop()
    {
        using var files = new TempFiles();
        var unknown = files.Make("notas.xyz");
        using var open = new OpenWindow(mac: true);
        MainWindowSamples.OpenMediaBar(open.Vm);
        ScreenBenchTests.Settle();
        var at = Middle(open, open.Named<Controls.MediaBar>("MediaBody").FindControl<ScrollViewer>("MediaScroll")!);
        var data = FilesFromFinder(open, unknown);
        open.Vm.StatusText = string.Empty;

        Assert.Equal(DragDropEffects.Copy, DragOver(open, at, data));
        Assert.True(open.Window.IsMediaDropLit);

        Drop(open, at, data);

        Assert.False(open.Window.IsMediaDropLit);
        // The import ran (out of the drop): a file it does not know is counted and said.
        Assert.False(string.IsNullOrEmpty(open.Vm.StatusText));
    }

    [AvaloniaFact]
    public void A_card_of_the_program_still_moves_to_another_tab_and_nothing_is_imported()
    {
        using var open = new OpenWindow(mac: true);
        MainWindowSamples.OpenMediaBar(open.Vm);
        ScreenBenchTests.Settle();
        var card = open.Vm.MediaItems.First();
        var tabs = open.Vm.MediaTabs.ToList();
        var other = tabs.First(t => !string.Equals(t, card.Category, StringComparison.OrdinalIgnoreCase));
        var list = open.Named<Controls.MediaBar>("MediaBody").FindControl<ListBox>("MediaTabsList")!;
        var row = (Control)list.ContainerFromIndex(tabs.IndexOf(other))!;
        var at = Middle(open, row);
        var data = PlaylistDrag.Carrying(PlaylistDrag.Media, (IReadOnlyList<MediaItem>)[card]);
        open.Vm.StatusText = string.Empty;

        DragOver(open, at, data);
        Assert.False(open.Window.IsMediaDropLit);
        Drop(open, at, data);

        Assert.Equal(other, card.Category, StringComparer.OrdinalIgnoreCase);
        Assert.DoesNotContain("archivo", open.Vm.StatusText, StringComparison.OrdinalIgnoreCase);
    }
}
