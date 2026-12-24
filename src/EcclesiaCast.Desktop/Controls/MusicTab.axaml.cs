using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using EcclesiaCast.Desktop.Services;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Controls;

/// <summary>
/// The Music tab of the text tools: the list of audios and its player. What
/// each key and the double click do is <see cref="AudioListKeys"/>'; the menu
/// of each audio is <see cref="MediaMenus.Audio"/>; the fold of the list is
/// the window's (<see cref="FoldRequested"/>, then <see cref="ShowList"/>).
/// </summary>
public sealed partial class MusicTab : UserControl
{
    public MusicTab()
    {
        InitializeComponent();
        // On the way down: the list moves its choice with the keys, and takes the press.
        AudioList.AddHandler(KeyDownEvent, OnListKey, RoutingStrategies.Tunnel);
        AudioList.AddHandler(PointerPressedEvent, OnListPressed, RoutingStrategies.Tunnel, handledEventsToo: true);
        AudioList.AddHandler(ContextRequestedEvent, OnListMenu);
        // Audios dropped from the Finder (WPF's AudioList_DragOver and _Drop).
        DragDrop.SetAllowDrop(AudioList, true);
        AudioList.AddHandler(DragDrop.DragEnterEvent, OnFilesOver);
        AudioList.AddHandler(DragDrop.DragOverEvent, OnFilesOver);
        AudioList.AddHandler(DragDrop.DropEvent, OnFilesDropped);
    }

    /// <summary>Audio files are taken; anything else gets the «no» pointer.</summary>
    private void OnFilesOver(object? sender, DragEventArgs e)
    {
        e.DragEffects = FileDrops.AudioListTakes(DroppedFiles.Of(e)) ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }

    private void OnFilesDropped(object? sender, DragEventArgs e)
    {
        if (DroppedFiles.Of(e) is { } files && DataContext is MainViewModel vm)
            vm.AddAudioFiles(files);
        e.Handled = true;
    }

    /// <summary>«Spotify u otro reproductor», where the system gives it; added once, at the end.</summary>
    public void AttachNowPlaying(INowPlaying? player)
    {
        if (player is not null && NowPlayingSlot.Content is null)
            NowPlayingSlot.Content = new NowPlayingPanel(player);
    }

    /// <summary>The menu of an audio that is open, for the tests.</summary>
    internal ContextMenu? OpenMenu { get; private set; }

    /// <summary>A click on the title «AUDIOS»: the window folds the list.</summary>
    public event EventHandler? FoldRequested;

    /// <summary>The list, its buttons and the player show only while the list is open.</summary>
    public void ShowList(bool open, string title)
    {
        AudioListBox.IsVisible = open;
        AudioButtons.IsVisible = open;
        AudioPlayerPanel.IsVisible = open;
        AudioTitle.Text = title;
    }

    private void AudioTitle_PointerReleased(object? sender, PointerReleasedEventArgs e) =>
        FoldRequested?.Invoke(this, EventArgs.Empty);

    /// <summary>Enter plays the chosen audio; Supr (fn + borrar on a Mac) takes it out.</summary>
    private void OnListKey(object? sender, KeyEventArgs e)
    {
        // ⌘ + borrar, on a Mac, takes the audio out like Supr does.
        var macRemove = RemoveKey.IsCommandBackspace(e);
        if (DataContext is not MainViewModel vm || (e.KeyModifiers != KeyModifiers.None && !macRemove))
            return;

        AudioListKey? key = macRemove ? AudioListKey.Delete : e.Key switch
        {
            Key.Enter => AudioListKey.Enter,
            Key.Delete => AudioListKey.Delete,
            _ => null,
        };
        if (key is { } pressed && AudioListKeys.Press(vm, pressed))
            e.Handled = true;
    }

    /// <summary>The second press of a double click on an audio plays it.</summary>
    private void OnListPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.ClickCount != 2 || DataContext is not MainViewModel vm
            || !e.GetCurrentPoint(AudioList).Properties.IsLeftButtonPressed
            || TrackAt(e.Source) is not { } track)
            return;

        AudioListKeys.DoubleClick(vm, track);
        e.Handled = true;
    }

    private void OnListMenu(object? sender, ContextRequestedEventArgs e)
    {
        if (DataContext is not MainViewModel vm || (e.Source as Visual)?.FindAncestorOfType<ListBoxItem>(includeSelf: true) is not
            { DataContext: AudioTrackItem track } row)
            return;

        e.Handled = true;
        OpenMenu?.Close();
        OpenMenu = MainWindow.MenuOf(MediaMenus.Audio(vm, track));
        OpenMenu.Placement = e.TryGetPosition(row, out _) ? PlacementMode.Pointer : PlacementMode.Bottom;
        OpenMenu.PlacementTarget = row;
        OpenMenu.Open(row);
    }

    private static AudioTrackItem? TrackAt(object? source) =>
        (source as Visual)?.FindAncestorOfType<ListBoxItem>(includeSelf: true)?.DataContext as AudioTrackItem;
}
