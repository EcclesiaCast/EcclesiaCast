using EcclesiaCast.Core.Ui;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Presentation.Services;

/// <summary>What only the window can do for a step of the tour. Elements go by their name in it.</summary>
public interface ITourStage
{
    /// <summary>Whether the element is the section or lives inside it; false if the window has no such element.</summary>
    bool IsInside(string element, string section);

    /// <summary>The tab of the text tools that is chosen.</summary>
    string? ChosenToolTab { get; }

    void ChooseToolTab(string name);

    /// <summary>The sizes the operator dragged, taken into the layout before it changes.</summary>
    void CaptureSizes();

    void ApplyLayout();

    void SaveLayout();

    /// <summary>Closes the menu, list or window a step opened, and takes its frame away.</summary>
    void CloseOpened();

    /// <summary>Opens a menu of the bar at the top.</summary>
    void OpenMenu(string name);

    /// <summary>The «➕ Agregar» menu of the songs.</summary>
    void OpenAddMenu();

    /// <summary>The «🕘 Historial» of the Bible.</summary>
    void OpenBibleHistory();

    /// <summary>One of the program's windows, beside the card (see <see cref="TourActions.Windows"/>).</summary>
    void OpenWindow(string id);

    /// <summary>Frames an element of the window the step opened; null takes the frame away.</summary>
    void Highlight(string? element);
}

/// <summary>
/// One run of the welcome tour or of a tutorial over the operator's window:
/// what each step needs before its card shows (the tab of Canciones or Biblia,
/// what is folded away around it, what it opens) and how everything goes back
/// when the tour ends. Made when the tour starts, so it remembers how the
/// window was.
/// </summary>
public sealed class TourDirector
{
    /// <summary>How the window was folded before a step opened what it talks about.</summary>
    private sealed record ViewBefore(
        bool Tools, bool Library, bool Playlist, bool PlaylistByGrid, bool Media, bool Rail, int MergedTab);

    private readonly MainViewModel _vm;
    private readonly MainLayout _layout;
    private readonly ITourStage _stage;
    private readonly bool _wasOnBible;
    private readonly ViewBefore _before;

    // What the current step opened, so the next step can close it.
    private string? _action;

    // What the tour changed for good, put back when it ends.
    private string? _toolTabBefore;
    private bool? _gridViewBefore;

    public TourDirector(MainViewModel vm, MainLayout layout, ITourStage stage)
    {
        ArgumentNullException.ThrowIfNull(vm);
        ArgumentNullException.ThrowIfNull(layout);
        ArgumentNullException.ThrowIfNull(stage);
        _vm = vm;
        _layout = layout;
        _stage = stage;
        _wasOnBible = vm.IsBibleTabActive;
        _before = new(layout.ToolsCollapsed, layout.LibraryCollapsed, layout.PlaylistCollapsed, layout.PlaylistFoldedByGrid,
            layout.MediaCollapsed, layout.LeftRail, vm.MergedTab);
    }

    /// <summary>
    /// What a step needs before its card shows. What the step before it opened
    /// is closed first. Null when the tour ends: everything goes back as it was.
    /// </summary>
    public void Prepare(TourStep? step)
    {
        if (step is null)
        {
            End();
            return;
        }

        var changed = step.Open != _action;
        if (changed)
        {
            _stage.CloseOpened();
            _action = step.Open;
        }

        ShowLibraryTab(TourParts.WantsBibleTab(step));
        Reveal(step);
        if (changed && step.Open is { } action)
            Run(action);
        _stage.Highlight(step.Highlight);
    }

    private void End()
    {
        _stage.CloseOpened();
        _action = null;
        ShowLibraryTab(_wasOnBible);
        if (_gridViewBefore is { } grid)
            _vm.IsBibleGridView = grid;
        _gridViewBefore = null;
        if (_toolTabBefore is { } tab)
            _stage.ChooseToolTab(tab);
        _toolTabBefore = null;
        RestoreView();
    }

    /// <summary>
    /// Opens whatever is folded away around what the step talks about: the
    /// tools shrunk to icons, the library or the playlist (or the rail that
    /// stands for both), the media bar, and the LIVE tab of the box it shares
    /// with PREVIEW. It all goes back when the tour ends.
    /// </summary>
    private void Reveal(TourStep step)
    {
        var parts = TourParts.ElementsOf(step);
        bool Needs(params string[] sections) =>
            parts.Any(part => sections.Any(section => _stage.IsInside(part, section)));

        var tools = _layout.ToolsCollapsed && Needs(TourParts.ToolsPanel);
        var rail = _layout.LeftRail && Needs(TourParts.LibraryPanel, TourParts.PlaylistPanel);
        var library = _layout.LibraryCollapsed
            && (Needs(TourParts.LibraryBody) || parts.Contains(TourParts.LibraryPanel));
        var playlist = _layout.PlaylistCollapsed && Needs(TourParts.PlaylistPanel);
        var media = _layout.MediaCollapsed && Needs(TourParts.MediaPanel);

        if (tools || rail || library || playlist || media)
        {
            _stage.CaptureSizes();
            if (tools)
                _layout.ToolsCollapsed = false;
            if (rail)
                _layout.LeftRail = false;
            if (library)
                _layout.LibraryCollapsed = false;
            if (playlist)
                _layout.PlaylistCollapsed = _layout.PlaylistFoldedByGrid = false;
            if (media)
                _layout.MediaCollapsed = false;
            _stage.ApplyLayout();
        }

        if (Needs(TourParts.LivePanel) && _vm.IsOutputMerged)
            _vm.MergedTab = 0;
    }

    private void RestoreView()
    {
        _stage.CaptureSizes();
        _layout.ToolsCollapsed = _before.Tools;
        _layout.LibraryCollapsed = _before.Library;
        _layout.PlaylistCollapsed = _before.Playlist;
        _layout.PlaylistFoldedByGrid = _before.PlaylistByGrid;
        _layout.MediaCollapsed = _before.Media;
        _layout.LeftRail = _before.Rail;
        _stage.ApplyLayout();
        // The Bible grid, shown by a step, may have saved the layout opened up.
        _stage.SaveLayout();
        _vm.MergedTab = _before.MergedTab;
    }

    private void ShowLibraryTab(bool? bible)
    {
        if (bible is not { } wantBible || _vm.IsBibleTabActive == wantBible)
            return;

        var command = wantBible ? _vm.ShowBibleTabCommand : _vm.ShowSongsTabCommand;
        if (command.CanExecute(null))
            command.Execute(null);
    }

    private void Run(string action)
    {
        if (TourActions.TryGetWindow(action, out var window))
        {
            _stage.OpenWindow(window);
            return;
        }

        if (TourActions.TryGetElementName(action, out var name))
        {
            if (action.StartsWith(TourActions.MenuPrefix, StringComparison.Ordinal))
            {
                _stage.OpenMenu(name);
            }
            else
            {
                _toolTabBefore ??= _stage.ChosenToolTab;
                _stage.ChooseToolTab(name);
            }

            return;
        }

        switch (action)
        {
            case TourActions.AddMenu:
                _stage.OpenAddMenu();
                break;
            case TourActions.BibleHistory:
                _stage.OpenBibleHistory();
                break;
            case TourActions.BibleGrid:
            case TourActions.BibleList:
                _gridViewBefore ??= _vm.IsBibleGridView;
                _vm.IsBibleGridView = action == TourActions.BibleGrid;
                break;
        }
    }
}
