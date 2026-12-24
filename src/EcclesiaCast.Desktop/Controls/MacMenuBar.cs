using Avalonia.Controls;
using Avalonia.Interactivity;
using EcclesiaCast.Presentation.Platform;

namespace EcclesiaCast.Desktop.Controls;

/// <summary>
/// The menu of a Mac, up in the system's bar (plan, section 13), made from
/// the rows of <see cref="MainMenu"/>: they are written once, there. The
/// program's menu (the first one, «EcclesiaCast») has «Acerca de», «Ajustes…»
/// and «Salir» where a Mac has them, and the window's menus (Archivo, Edición…)
/// follow, without those three. A row up here does what the row of the window
/// does: a click on it is a click on that row (its command, its
/// <see cref="MenuRequest"/>, its tick). What changes while the program runs
/// (ticks, the tutorials, «Colaborar…», the countdown) is read again from the
/// window's rows each time the system is about to show a menu or to use one
/// of its keys (<see cref="NativeMenu.NeedsUpdate"/>).
/// </summary>
public sealed class MacMenuBar
{
    /// <summary>The rows that go in the program's menu and nowhere else on a Mac.</summary>
    private static readonly MenuRequest[] ProgramRows = [MenuRequest.About, MenuRequest.Settings, MenuRequest.Exit];

    private readonly MainMenu _source;

    // Each menu of the bar and the window's menu it is read from.
    private readonly Dictionary<NativeMenuItem, MenuItem> _sources = new();

    public MacMenuBar(MainMenu source)
    {
        ArgumentNullException.ThrowIfNull(source);
        _source = source;
        ProgramMenu = new NativeMenu();
        WindowMenu = new NativeMenu();
        ProgramMenu.NeedsUpdate += (_, _) => FillProgramMenu();
        BuildWindowMenu();
        FillProgramMenu();
        // Some rows take their words from the view model, which the window is
        // given after this: read them again once they are written.
        source.DataContextChanged += (_, _) => Avalonia.Threading.Dispatcher.UIThread.Post(Refresh);
    }

    /// <summary>The first menu of the bar, named after the program by macOS: it goes on the Application.</summary>
    public NativeMenu ProgramMenu { get; }

    /// <summary>Archivo, Edición, Canciones… : they go on the operator's window.</summary>
    public NativeMenu WindowMenu { get; }

    /// <summary>A row as a Mac shows it: «_Archivo» is «Archivo» (the «_» is Windows' Alt key).</summary>
    public static string Plain(object? header)
    {
        var text = header as string ?? string.Empty;
        var plain = new System.Text.StringBuilder(text.Length);
        for (var i = 0; i < text.Length; i++)
        {
            if (text[i] == '_' && i + 1 < text.Length)
                i++;
            plain.Append(text[i]);
        }

        return plain.ToString();
    }

    /// <summary>Reads every row of the window's menus again, as the system does before it shows them.</summary>
    public void Refresh()
    {
        FillProgramMenu();
        foreach (var top in WindowMenu.Items.OfType<NativeMenuItem>())
        {
            if (top.Menu is { } menu && Source(top) is { } source)
                Fill(menu, source);
        }
    }

    private void BuildWindowMenu()
    {
        foreach (var top in _source.MenuBar.Items.OfType<MenuItem>())
        {
            var menu = new NativeMenu();
            var item = new NativeMenuItem { Header = Plain(top.Header), Menu = menu };
            _sources[item] = top;
            menu.NeedsUpdate += (_, _) => Opening(item);
            WindowMenu.Items.Add(item);
            Fill(menu, top);
        }
    }

    /// <summary>
    /// What happens when the system is about to show one of the window's menus
    /// (or use one of its keys): what the window does when that menu opens (the
    /// ticks of Ver, the tutorials of Ayuda), then its rows as they are now.
    /// </summary>
    internal void Opening(NativeMenuItem top)
    {
        if (top.Menu is not { } menu || Source(top) is not { } source)
            return;

        source.RaiseEvent(new RoutedEventArgs(MenuItem.SubmenuOpenedEvent, source));
        Fill(menu, source);
    }

    /// <summary>The program's menu, read again (as the system does before it shows it).</summary>
    internal void ProgramMenuOpening() => FillProgramMenu();

    private MenuItem? Source(NativeMenuItem item) => _sources.GetValueOrDefault(item);

    private void FillProgramMenu()
    {
        ProgramMenu.Items.Clear();
        foreach (var request in ProgramRows)
        {
            if (request == MenuRequest.Exit)
                ProgramMenu.Items.Add(new NativeMenuItemSeparator());
            if (_source.Row(request) is { } row)
            {
                var item = Mirror(row);
                // While a dialog waits for an answer, the window under it takes
                // nothing: neither do these three, which stay up when it is in front.
                if (Views.Modal.IsRunning)
                    item.IsEnabled = false;
                if (request == MenuRequest.Exit)
                {
                    item.Header = SystemTexts.MacQuitRow;
                    item.Gesture = new Avalonia.Input.KeyGesture(Avalonia.Input.Key.Q, Avalonia.Input.KeyModifiers.Meta);
                }

                ProgramMenu.Items.Add(item);
            }
        }
    }

    /// <summary>The rows of <paramref name="source"/>, again, as they are now.</summary>
    private void Fill(NativeMenu menu, MenuItem source)
    {
        menu.Items.Clear();
        foreach (var child in source.Items)
        {
            switch (child)
            {
                case Separator:
                    menu.Items.Add(new NativeMenuItemSeparator());
                    break;
                case MenuItem { Tag: MenuRequest request } when ProgramRows.Contains(request):
                    break;
                case MenuItem row when row.Items.OfType<object>().Any(i => i is MenuItem or Separator):
                    var sub = new NativeMenu();
                    var holder = Mirror(row);
                    holder.Menu = sub;
                    Fill(sub, row);
                    menu.Items.Add(holder);
                    break;
                case MenuItem row:
                    menu.Items.Add(Mirror(row));
                    break;
            }
        }

        Tidy(menu);
    }

    /// <summary>One row of the window, as a row of the bar that clicks it.</summary>
    private static NativeMenuItem Mirror(MenuItem row)
    {
        var item = new NativeMenuItem
        {
            Header = Plain(row.Header),
            Gesture = row.InputGesture,
            IsVisible = row.IsVisible,
            IsEnabled = CanClick(row),
            ToggleType = row.ToggleType,
            IsChecked = row.IsChecked,
            ToolTip = ToolTip.GetTip(row) as string,
        };
        item.Click += (_, _) => Click(row);
        return item;
    }

    /// <summary>
    /// What a click on the row of the window does: its command, its request
    /// to the window and its tick (MenuItem's own handling of a click).
    /// </summary>
    internal static void Click(MenuItem row)
    {
        if (!CanClick(row))
            return;

        // A click raised from code reaches the row's handlers, but neither
        // ticks it nor runs its command: the menu does those for a click of
        // the pointer or a key. They are done here, in the same order.
        if (row.ToggleType == MenuItemToggleType.CheckBox)
            row.IsChecked = !row.IsChecked;
        var click = new RoutedEventArgs(MenuItem.ClickEvent);
        row.RaiseEvent(click);
        if (!click.Handled && row.Command is { } command && command.CanExecute(row.CommandParameter))
            command.Execute(row.CommandParameter);
    }

    /// <summary>
    /// The row is on: turned on itself and its command (if any) can run. Not
    /// IsEffectivelyEnabled, which a row of a closed menu does not keep up to date.
    /// </summary>
    private static bool CanClick(MenuItem row) =>
        row.IsEnabled && (row.Command is not { } command || command.CanExecute(row.CommandParameter));

    /// <summary>No line at the top, at the bottom or twice in a row, counting only the rows that show.</summary>
    private static void Tidy(NativeMenu menu)
    {
        var rows = menu.Items.ToList();
        var keep = new List<NativeMenuItemBase>();
        var shown = false;
        var lineWaiting = false;
        foreach (var row in rows)
        {
            if (row is NativeMenuItemSeparator)
            {
                lineWaiting = shown;
                continue;
            }

            if (row is NativeMenuItem { IsVisible: false })
            {
                keep.Add(row);
                continue;
            }

            if (lineWaiting)
                keep.Add(new NativeMenuItemSeparator());
            lineWaiting = false;
            shown = true;
            keep.Add(row);
        }

        menu.Items.Clear();
        foreach (var row in keep)
            menu.Items.Add(row);
    }
}
