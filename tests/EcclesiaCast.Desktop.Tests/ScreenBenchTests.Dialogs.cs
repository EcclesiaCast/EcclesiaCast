using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.ViewModels;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.ScreenSamples;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>
/// The simple dialogs (batch 15), with the same sample data as
/// DialogScreens in the WPF bench. Here the real window is shown in memory,
/// which is on no screen.
/// </summary>
public sealed partial class ScreenBenchTests
{
    [AvaloniaFact]
    public void The_choice_window_is_drawn()
    {
        var picture = DrawWindow(new ChoiceWindow(
            "Ya existe una canción",
            "En la biblioteca ya hay una canción que se llama «Cuán grande es Él». ¿Qué hacemos con la que estás importando?",
            ["Guardar las dos", "Reemplazar la que estaba", "Saltear esta"],
            "Hacer lo mismo con las que quedan"), "elegir");

        Assert.Equal(440, picture.Width);
    }

    [AvaloniaFact]
    public void The_text_prompt_is_drawn() =>
        DrawWindow(new TextPromptWindow("Nueva pestaña", "Nombre de la pestaña", "Campamento"), "texto-pedir");

    [AvaloniaFact]
    public void The_prompt_for_two_texts_is_drawn()
    {
        var window = new TextPromptWindow("Renombrar la Biblia", "Nombre", "Reina Valera 1909");
        window.AddSecondField("Abreviatura", "RV1909");

        DrawWindow(window, "texto-pedir-dos");
    }

    /// <summary>Tanda 28n-bis: «Versículos de la Biblia…», with three Bibles installed and a second version chosen.</summary>
    [AvaloniaFact]
    public void The_verses_prompt_is_drawn() =>
        DrawWindow(new VersesPromptWindow(
            "Versículos de la Biblia", "Pasaje (por ejemplo Juan 2:3-7 o Salmo 23):",
            new EcclesiaCast.Presentation.Services.VersesRequest(string.Empty, 2, EcclesiaCast.Core.Presentation.VerseLook.Sermon, "NTV", "RVR"),
            true, (_, _) => null, ["RVR", "NTV", "NVI"]), "pregunta-versiculos");

    /// <summary>Tanda 28y: the announcement with a QR code, new and changing the link of one made.</summary>
    [AvaloniaFact]
    public void The_announcement_with_a_QR_code_is_drawn()
    {
        DrawWindow(new QrAnnouncementWindow(content: "https://ecclesiacast.org"), "anuncio-qr");
        DrawWindow(new QrAnnouncementWindow(onlyCode: true, "https://ecclesiacast.org"), "anuncio-qr-cambiar");
    }

    /// <summary>Tanda 28o: the windows of the copies, with the BackupSamples both benches compile.</summary>
    [AvaloniaFact]
    public void The_window_that_saves_a_copy_is_drawn() =>
        DrawWindow(new BackupExportWindow(new BackupExportViewModel(BackupSamples.Files, BackupSamples.Missing)), "copia-guardar");

    [AvaloniaFact]
    public void The_window_that_restores_a_copy_is_drawn() =>
        DrawWindow(new BackupRestoreWindow(new BackupRestoreViewModel(BackupSamples.Contents, carriesFiles: true)), "copia-restaurar");

    [AvaloniaFact]
    public void The_window_of_the_conflicts_of_a_copy_is_drawn() =>
        DrawWindow(new BackupConflictsWindow(new BackupConflictsViewModel(BackupSamples.Conflicts(), new Dictionary<string, string>())),
            "copia-conflictos");

    [AvaloniaFact]
    public void The_progress_of_a_copy_is_drawn()
    {
        // The work waits until the window closes: the picture is the bar at 42 %.
        var window = new BackupProgressWindow("Guardar una copia", "Guardando la biblioteca y sus archivos…",
            (_, cancellation) => cancellation.WaitHandle.WaitOne(TimeSpan.FromSeconds(10)));
        window.ShowProgress(0.42);
        DrawWindow(window, "copia-progreso");
    }

    [AvaloniaFact]
    public void A_question_is_drawn() =>
        DrawWindow(new NoticeWindow(
            "La canción va a la papelera y se puede recuperar durante 30 días.",
            "¿Eliminar «Cuán grande es Él»?", NoticeKind.Question, ["Cancelar", "Eliminar"], 1, 0), "aviso-pregunta");

    [AvaloniaFact]
    public void A_destructive_question_is_drawn() =>
        DrawWindow(new NoticeWindow(
            "Se borra para siempre. No hay forma de recuperarla.",
            "¿Vaciar la papelera?", NoticeKind.Warning, ["Cancelar", "Vaciar"], 1, 0, destructive: true),
            "aviso-destructivo");

    [AvaloniaFact]
    public void A_notice_with_the_on_top_icon_is_drawn() =>
        DrawWindow(new NoticeWindow(
            $"Las imágenes marcadas con {Notice.OnTopIconMark} van encima de todo, también de la letra.",
            "Va encima de todo", NoticeKind.Info, ["Entendido"], 0, 0), "aviso-con-icono");

    [AvaloniaFact]
    public void An_error_without_a_title_is_drawn() =>
        DrawWindow(new NoticeWindow(
            "No se pudo abrir el archivo. Puede que esté dañado o que lo esté usando otro programa.",
            null, NoticeKind.Error, ["Cancelar", "No guardar", "Guardar"], 2, 0), "aviso-error-sin-titulo");

    [AvaloniaFact]
    public void The_loading_screen_is_drawn() => DrawWindow(new SplashWindow(), "carga");

    [AvaloniaTheory]
    [InlineData("acerca-de", false)]
    [InlineData("acerca-de-primera-vez", true)]
    public void The_about_window_is_drawn(string name, bool firstRun) =>
        DrawWindow(new AboutWindow(new RecordingShell(), "1.5.0", firstRun), name);

    [AvaloniaFact]
    public void What_is_missing_on_a_Mac_is_drawn() =>
        DrawWindow(new MissingOnMacWindow("1.7.0"), "que-falta-en-mac");

    [AvaloniaFact]
    public void The_licenses_are_drawn() => DrawWindow(new LicensesWindow(), "licencias");

    [AvaloniaFact]
    public void The_transitions_are_drawn() =>
        DrawWindow(new TransitionsWindow(new MemorySettings()), "transiciones");

    [AvaloniaTheory]
    [InlineData("comentarios", FeedbackReason.Menu)]
    [InlineData("comentarios-al-cerrar", FeedbackReason.Closing)]
    [InlineData("comentarios-tras-un-cierre", FeedbackReason.AfterCrash)]
    public void The_comments_are_drawn(string name, FeedbackReason reason)
    {
        var folder = Path.Combine(Path.GetTempPath(), "ecclesiacast-banco-sin-registro");
        var session = new FeedbackSession(new MemorySettings(), folder);

        DrawWindow(new FeedbackWindow(session.CreateForm(reason)), name);
    }

    [AvaloniaFact]
    public void The_quick_text_editor_is_drawn() =>
        DrawWindow(new QuickTextWindow("Cuán grande es Él,\nmi corazón entona la canción"), "texto-rapido", 326);

    [AvaloniaFact]
    public void The_countdown_is_drawn() =>
        DrawWindow(new CountdownWindow(new CountdownViewModel(CountdownSettings.Default, false)), "cuenta-regresiva");

    [AvaloniaFact]
    public void A_running_countdown_is_drawn() =>
        DrawWindow(new CountdownWindow(new CountdownViewModel(
            new CountdownSettings(10, "19:00", "La reunión empieza en", "¡Bienvenidos!"), true)),
            "cuenta-regresiva-en-marcha");

    [AvaloniaFact]
    public void A_running_countdown_with_the_logo_behind_and_black_at_zero_is_drawn() =>
        DrawWindow(new CountdownWindow(new CountdownViewModel(
            new CountdownSettings(5, "10:30", "Empezamos en", "¡Bienvenidos!")
            {
                Style = CountdownStyle.Presets.Single(s => s.Name == "Neón"),
                Place = CountdownPlace.Both,
                Backdrop = CountdownBackdrop.Logo,
                StreamBackdrop = true,
                EndAction = CountdownEndAction.Black,
            }, true)), "cuenta-regresiva-logo-y-negro");

    [AvaloniaTheory]
    [InlineData("Moderno", "cuenta-regresiva-moderno")]
    [InlineData("Elegante", "cuenta-regresiva-elegante")]
    public void The_countdown_is_drawn_in_a_ready_style(string style, string name) =>
        DrawWindow(new CountdownWindow(new CountdownViewModel(
            new CountdownSettings(5, "10:30", "Empezamos en", "¡Bienvenidos!")
            {
                Style = CountdownStyle.Presets.Single(s => s.Name == style),
            }, false)), name);

    // Work that never ends: showing the window starts it, and the picture is
    // of the start. Nothing is copied or downloaded.
    [AvaloniaFact]
    public void The_light_copy_is_drawn() =>
        DrawWindow(new LightCopyWindow(new LightCopyViewModel(
            "Fondo de olas 4K", (_, _) => new TaskCompletionSource<bool>().Task)), "copia-liviana");

    [AvaloniaFact]
    public void The_youtube_download_is_drawn() =>
        DrawWindow(new YouTubeDownloadWindow(new YouTubeDownloadViewModel(
            "abcdefghijk", "Alabanza en vivo", hasFfmpeg: true,
            (_, _) => new TaskCompletionSource<string?>().Task)), "descargar-youtube");

    /// <summary>
    /// A whole dialog in memory, at its own width. <paramref name="height"/>
    /// is for the windows with a fixed one, without the system's title bar.
    /// </summary>
    internal static Avalonia.PixelSize DrawWindow(Window window, string name, double? height = null, Action? whileOpen = null)
    {
        if (height is { } fixedHeight)
            window.Height = fixedHeight;
        window.Show();
        Settle();
        whileOpen?.Invoke();
        var size = Save(window.CaptureRenderedFrame()!, name);
        window.Close();
        return size;
    }
}
