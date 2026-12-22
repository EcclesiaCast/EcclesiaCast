using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using EcclesiaCast.Data.Persistence;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>
/// The Mac's windows of the copies (tanda 28o): what they show and what
/// their buttons do. What they say is <see cref="BackupWindowsParityTests"/>'s.
/// </summary>
public sealed class BackupWindowTests
{
    private static void Press(Window window, string text) => DialogWindowTests.Press(window, text);

    private static T Named<T>(Window window, string name) where T : Control =>
        window.GetLogicalDescendants().OfType<T>().Single(control => control.Name == name);

    private static IReadOnlyList<LibraryFile> Files() =>
    [
        new(@"C:\Fotos\fondo.jpg", "Fondos", 3 * 1024 * 1024, null, 0),
        new(@"C:\Fotos\cielo.jpg", "Fondos", 1024 * 1024, null, 0),
        new("/Users/iglesia/Movies/anuncio.mp4", "Anuncios", 2L * 1024 * 1024 * 1024, "/Users/iglesia/p.png", 1024),
    ];

    [AvaloniaFact]
    public void Saving_lists_each_group_with_its_tick_and_the_total_follows_them()
    {
        var model = new BackupExportViewModel(Files(), missing: 2);
        var window = new BackupExportWindow(model);
        window.Show();

        var boxes = window.GetLogicalDescendants().OfType<CheckBox>().ToList();
        Assert.Equal(2, boxes.Count);
        Assert.All(boxes, box => Assert.True(box.IsChecked));
        Assert.Equal(["Fondos", "Anuncios"], model.Rows.Select(row => row.Title));
        Assert.Equal("2 archivos · 4,0 MB", model.Rows[0].Detail.Replace('.', ','));
        Assert.Equal("2 archivos de la biblioteca no están en esta computadora, así que no pueden ir en la copia.", model.Warning);
        Assert.False(Named<TextBlock>(window, "NoFilesText").IsVisible);

        Press(window, "Nada");
        Assert.Equal("La copia va a ser chica: sólo la biblioteca, sin archivos.", Named<TextBlock>(window, "TotalText").Text);
        Assert.Empty(model.ChosenFiles);

        boxes[0].IsChecked = true;
        Assert.Equal(2, model.ChosenFiles.Count);
        Press(window, "Todo");
        Assert.Equal(3, model.ChosenFiles.Count);

        Press(window, "Guardar la copia…");
        Assert.True(window.Accepted);
        Assert.False(window.IsVisible);
    }

    [AvaloniaFact]
    public void Saving_without_files_says_so_in_place_of_the_list()
    {
        var window = new BackupExportWindow(new BackupExportViewModel([], missing: 0));
        window.Show();

        Assert.True(Named<TextBlock>(window, "NoFilesText").IsVisible);
        Assert.DoesNotContain(window.GetLogicalDescendants().OfType<Button>(), b => Equals(b.Content, "Todo") && b.IsEffectivelyVisible);

        Press(window, "Cancelar");
        Assert.False(window.Accepted);
    }

    private static LibraryContents Contents() =>
        new(Songs: 44, Sermons: 0, Bibles: 2, Themes: 3, Playlists: 1,
            [new MediaTabCount("Fondos", 5), new MediaTabCount(LibraryPackage.LogosGroup, 1), new MediaTabCount(LibraryPackage.MusicGroup, 2)],
            Files: 8);

    [AvaloniaFact]
    public void Restoring_lists_each_kind_greys_out_the_empty_ones_and_needs_one_ticked()
    {
        var model = new BackupRestoreViewModel(Contents(), carriesFiles: true);
        var window = new BackupRestoreWindow(model);
        window.Show();

        var boxes = window.GetLogicalDescendants().OfType<CheckBox>().ToList();
        Assert.Equal(["Canciones", "Sermones", "Biblias", "Temas", "Playlists", "Medios · Fondos", "Logos", "Música"],
            model.Parts.Select(part => part.Title));
        Assert.Equal(["44 canciones", "(la copia no tiene)", "2 versiones", "3 temas", "1 playlist", "5 medios", "1 logo", "2 pistas"],
            model.Parts.Select(part => part.Detail));
        Assert.False(boxes[1].IsEnabled);
        Assert.Equal("La copia tiene 44 canciones, 0 sermones, 2 versiones de la Biblia, 3 temas, 8 medios, 1 playlist "
                     + "y 8 archivos de imágenes, videos y música.", Named<TextBlock>(window, "SummaryText").Text);

        Assert.True(Named<RadioButton>(window, "MergeOption").IsChecked);
        Named<RadioButton>(window, "ReplaceOption").IsChecked = true;
        Assert.Equal(RestoreMode.Replace, model.Mode);
        Assert.False(Named<RadioButton>(window, "MergeOption").IsChecked);

        Press(window, "Nada");
        Assert.False(Named<Button>(window, "AcceptButton").IsEnabled);
        Press(window, "Seguir");
        Assert.False(window.Accepted);

        boxes[0].IsChecked = true;
        Assert.Equal("Sólo lo marcado: lo que tengas de eso pasa a ser lo de la copia, y lo demás queda como está.",
            Named<TextBlock>(window, "ReplaceDetail").Text);
        Press(window, "Seguir");
        Assert.True(window.Accepted);
        Assert.True(model.Selection.Songs);
        Assert.False(model.Selection.Themes);
    }

    private static RestoreConflict Conflict(ConflictKind kind, string name, bool identical, string? tab = null, long? size = null) => new()
    {
        Kind = kind, Name = name, Tab = tab, SourceId = 1, TargetId = 1, Identical = identical,
        Action = identical ? ConflictAction.Skip : ConflictAction.Copy,
        CurrentPath = kind is ConflictKind.Media or ConflictKind.Music ? "/aca/" + name : null,
        CurrentSize = size, CurrentCreated = size is null ? null : new DateTime(2026, 12, 1),
        CurrentModified = size is null ? null : new DateTime(2026, 12, 20),
        CopyPath = kind is ConflictKind.Media or ConflictKind.Music ? @"C:\alla\" + name : null,
    };

    [AvaloniaFact]
    public void The_conflicts_start_with_the_different_ones_and_the_buttons_act_on_what_is_shown()
    {
        var conflicts = new[]
        {
            Conflict(ConflictKind.Song, "Sublime gracia", identical: false),
            Conflict(ConflictKind.Song, "Cuán grande es Él", identical: true),
            Conflict(ConflictKind.Media, "fondo.jpg", identical: false, tab: "Fondos", size: 2048),
            Conflict(ConflictKind.Music, "ofrenda.mp3", identical: false),
        };
        var model = new BackupConflictsViewModel(conflicts, new Dictionary<string, string>());
        var window = new BackupConflictsWindow(model);
        window.Show();

        Assert.Equal("4 cosas de la copia ya están en tu biblioteca con el mismo nombre (1 es igual).",
            Named<TextBlock>(window, "HeadingText").Text);
        Assert.Equal(["Todo (4)", "Canciones (2)", "Fondos (1)", "Música (1)"], model.KindOptions.Select(o => o.Text));
        Assert.Equal(["Sólo las distintas (3)", "Sólo las iguales (1)", "Distintas e iguales (4)"], model.SamenessOptions);
        Assert.Equal(0, Named<ComboBox>(window, "SameFilter").SelectedIndex);
        Assert.Equal(["Sublime gracia", "fondo.jpg", "ofrenda.mp3"], model.Shown.Select(row => row.Name));
        Assert.Equal("Con las 3 que se ven:", Named<TextBlock>(window, "ApplyLabel").Text);
        Assert.Equal("De las 4: 3 vienen como copia, 1 no se trae. Lo demás de la copia se suma.",
            Named<TextBlock>(window, "TallyText").Text);

        // Each row offers the three choices, in WPF's order.
        var choices = window.GetLogicalDescendants().OfType<ComboBox>()
            .Where(box => box.Name is null).ToList();
        Assert.Equal(3, choices.Count);
        Assert.Equal(["Traer como copia", "Reemplazar lo que tengo", "No traer"], choices[0].Items.Cast<string>());

        // A picture and a song: what is known of each side.
        var fondo = model.Shown[1];
        Assert.True(fondo.HasFiles);
        Assert.Equal("Creado el 1/12/2026 · modificado el 20/12/2026 · 2 KB", fondo.CurrentInfo);
        Assert.Equal("La copia no trae el archivo.", fondo.CopyInfo);
        Assert.Equal("▶", fondo.CopyGlyph);
        Assert.Equal("♪", model.Shown[2].CurrentGlyph);
        Assert.Equal("El archivo no está en esta computadora.", model.Shown[2].CurrentInfo);

        Named<TextBox>(window, "SearchBox").Text = "gracia";
        Assert.Equal(["Sublime gracia"], model.Shown.Select(row => row.Name));
        Assert.Equal("Con la que se ve (1):", Named<TextBlock>(window, "ApplyLabel").Text);
        Press(window, "Reemplazar");
        Assert.Equal(ConflictAction.Replace, conflicts[0].Action);
        Assert.Equal(ConflictAction.Copy, conflicts[2].Action);

        Named<TextBox>(window, "SearchBox").Text = "nada así";
        Assert.True(Named<TextBlock>(window, "EmptyText").IsVisible);
        Assert.False(Named<WrapPanel>(window, "ApplyButtons").IsEnabled);

        Named<TextBox>(window, "SearchBox").Text = "";
        Named<ComboBox>(window, "SameFilter").SelectedIndex = 2;
        Assert.Equal("Con todas (4):", Named<TextBlock>(window, "ApplyLabel").Text);
        Press(window, "Lo sugerido");
        Assert.Equal([ConflictAction.Copy, ConflictAction.Skip, ConflictAction.Copy, ConflictAction.Copy], conflicts.Select(c => c.Action));
        Press(window, "No traer");
        Assert.Equal("4 no se traen. Lo demás de la copia se suma.", model.Tally);

        Press(window, "Sumar a la biblioteca");
        Assert.True(window.Accepted);
    }

    /// <summary>Runs the dispatcher until <paramref name="done"/> or the work is clearly stuck.</summary>
    private static void RunUntil(Func<bool> done)
    {
        for (var i = 0; i < 2000 && !done(); i++)
        {
            Dispatcher.UIThread.RunJobs();
            Thread.Sleep(5);
        }

        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaFact]
    public void The_progress_window_shows_how_far_it_went_and_closes_when_the_work_ends()
    {
        using var go = new ManualResetEventSlim();
        var window = new BackupProgressWindow("Guardar una copia", "Guardando la biblioteca…", (progress, _) =>
        {
            progress.Report(0.42);
            go.Wait(TimeSpan.FromSeconds(10));
        });
        var closed = false;
        window.Closed += (_, _) => closed = true;
        window.Show();

        Assert.Equal("Guardar una copia", window.Title);
        Assert.Equal("Guardando la biblioteca…", Named<TextBlock>(window, "HeadingText").Text);
        RunUntil(() => Named<TextBlock>(window, "StatusText").Text == "42 %");
        Assert.Equal("42 %", Named<TextBlock>(window, "StatusText").Text);
        Assert.Equal(42, Named<ProgressBar>(window, "Bar").Value, 3);
        Assert.False(closed);

        go.Set();
        RunUntil(() => closed);
        Assert.True(closed);
        Assert.True(window.Finished);
        Assert.Null(window.Error);
    }

    [AvaloniaFact]
    public void Closing_the_progress_window_cancels_and_it_waits_for_the_work_to_stop()
    {
        using var started = new ManualResetEventSlim();
        var window = new BackupProgressWindow("Restaurar la copia", "Sumando la copia a la biblioteca…", (_, cancellation) =>
        {
            started.Set();
            cancellation.WaitHandle.WaitOne(TimeSpan.FromSeconds(10));
            cancellation.ThrowIfCancellationRequested();
        });
        var closed = false;
        window.Closed += (_, _) => closed = true;
        window.Show();
        RunUntil(() => started.IsSet);

        // The close button of the window: it says it is cancelling and stays until the work stops.
        window.Close();
        Assert.False(closed);
        Assert.Equal("Cancelando…", Named<TextBlock>(window, "StatusText").Text);
        Assert.False(Named<Button>(window, "CancelButton").IsEnabled);

        RunUntil(() => closed);
        Assert.True(closed);
        Assert.False(window.Finished);
        Assert.True(window.Cancelled);
        Assert.Null(window.Error);
    }

    [AvaloniaFact]
    public void Work_that_fails_closes_the_progress_window_with_the_error()
    {
        var window = new BackupProgressWindow("Guardar una copia", "Guardando la biblioteca…",
            (_, _) => throw new IOException("El disco está lleno"));
        var closed = false;
        window.Closed += (_, _) => closed = true;
        window.Show();

        RunUntil(() => closed);
        Assert.False(window.Finished);
        Assert.Equal("El disco está lleno", window.Error?.Message);
    }

    [AvaloniaFact]
    public void Cancelar_stops_the_work()
    {
        var window = new BackupProgressWindow("Guardar una copia", "Guardando la biblioteca…", (_, cancellation) =>
        {
            cancellation.WaitHandle.WaitOne(TimeSpan.FromSeconds(10));
            cancellation.ThrowIfCancellationRequested();
        });
        var closed = false;
        window.Closed += (_, _) => closed = true;
        window.Show();

        Named<Button>(window, "CancelButton").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

        RunUntil(() => closed);
        Assert.True(window.Cancelled);
    }
}
