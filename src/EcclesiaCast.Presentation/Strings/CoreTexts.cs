using EcclesiaCast.Core.Bible;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Stage;
using EcclesiaCast.Core.Ui;

namespace EcclesiaCast.Presentation.Strings;

/// <summary>
/// The names and notices that Core keeps in Spanish (the Windows interface
/// reads them there), in the language of the program: one text per value.
/// </summary>
public static class CoreTexts
{
    /// <summary>
    /// A step of the welcome tour in the language of the program. It is told
    /// apart by the part it lights; the two that light nothing are the
    /// greeting (the first) and the goodbye.
    /// </summary>
    public static TourStep WelcomeStep(TourStep step)
    {
        ArgumentNullException.ThrowIfNull(step);
        return step.Target switch
        {
            WelcomeTour.Songs => step with { Title = Textos.Recorrido_Paso_CancionesTitulo, Text = Textos.Recorrido_Paso_CancionesTexto },
            WelcomeTour.Bible => step with { Title = Textos.Recorrido_Paso_BibliaTitulo, Text = Textos.Recorrido_Paso_BibliaTexto, MacText = Textos.Recorrido_Paso_BibliaTextoMac },
            WelcomeTour.Playlist => step with { Title = Textos.Recorrido_Paso_PlaylistTitulo, Text = Textos.Recorrido_Paso_PlaylistTexto },
            WelcomeTour.Slides => step with { Title = Textos.Recorrido_Paso_DiapositivasTitulo, Text = Textos.Recorrido_Paso_DiapositivasTexto },
            WelcomeTour.Media => step with { Title = Textos.Recorrido_Paso_MediosTitulo, Text = Textos.Recorrido_Paso_MediosTexto, MacText = Textos.Recorrido_Paso_MediosTextoMac },
            WelcomeTour.Tools => step with { Title = Textos.Recorrido_Paso_HerramientasTitulo, Text = Textos.Recorrido_Paso_HerramientasTexto },
            WelcomeTour.Output => step with { Title = Textos.Recorrido_Paso_SalidaTitulo, Text = Textos.Recorrido_Paso_SalidaTexto },
            WelcomeTour.ScreenButtons => step with { Title = Textos.Recorrido_Paso_BotonesTitulo, Text = Textos.Recorrido_Paso_BotonesTexto },
            WelcomeTour.GoLive => step with { Title = Textos.Recorrido_Paso_EnVivoTitulo, Text = Textos.Recorrido_Paso_EnVivoTexto },
            null when step == WelcomeTour.Steps[0] => step with { Title = Textos.Recorrido_Paso_SaludoTitulo, Text = Textos.Recorrido_Paso_SaludoTexto },
            null when step == WelcomeTour.Steps[^1] => step with { Title = Textos.Recorrido_Paso_FinTitulo, Text = Textos.Recorrido_Paso_FinTexto },
            _ => step,
        };
    }

    /// <summary><see cref="TourCard.Of"/> with its words in the language of the program.</summary>
    public static TourCard TourCardOf(TourRun run, IReadOnlyList<TourStep> steps, int index, bool welcome)
    {
        var card = TourCard.Of(run, steps, index, welcome);
        var first = run.IsFirst(index);
        var last = run.IsLast(index);
        return card with
        {
            Count = run.Count(steps, index) is { } count
                ? string.Format(Textos.Recorrido_Tarjeta_Cuenta, count.Number, count.Total)
                : null,
            Next = welcome && first ? Textos.Recorrido_Tarjeta_Empezar : last ? Textos.Recorrido_Tarjeta_Terminar : Textos.Recorrido_Tarjeta_Siguiente,
            Skip = welcome && first ? Textos.Recorrido_Tarjeta_AhoraNo : welcome ? Textos.Recorrido_Tarjeta_Saltar : Textos.Recorrido_Tarjeta_SalirTutorial,
        };
    }

    public static string BibleGroupName(BibleBookGroup group) => group switch
    {
        BibleBookGroup.Law => Textos.Biblia_Grupo_Ley,
        BibleBookGroup.History => Textos.Biblia_Grupo_Historicos,
        BibleBookGroup.Poetry => Textos.Biblia_Grupo_Poeticos,
        BibleBookGroup.MajorProphets => Textos.Biblia_Grupo_ProfetasMayores,
        BibleBookGroup.MinorProphets => Textos.Biblia_Grupo_ProfetasMenores,
        BibleBookGroup.Gospels => Textos.Biblia_Grupo_Evangelios,
        BibleBookGroup.Acts => Textos.Biblia_Grupo_Hechos,
        BibleBookGroup.PaulLetters => Textos.Biblia_Grupo_CartasDePablo,
        BibleBookGroup.GeneralLetters => Textos.Biblia_Grupo_CartasGenerales,
        _ => Textos.Biblia_Grupo_Apocalipsis,
    };

    public static string CountdownEndName(CountdownEndAction action) => action switch
    {
        CountdownEndAction.Video => Textos.Cuenta_AlTerminar_Video,
        CountdownEndAction.Background => Textos.Cuenta_AlTerminar_Fondo,
        CountdownEndAction.Announcement => Textos.Cuenta_AlTerminar_Anuncio,
        CountdownEndAction.Logo => Textos.Cuenta_AlTerminar_Logo,
        CountdownEndAction.Black => Textos.Cuenta_AlTerminar_Negro,
        _ => Textos.Cuenta_AlTerminar_Nada,
    };

    public static string StageBoxKindName(StageBoxKind kind) => kind switch
    {
        StageBoxKind.LiveText => Textos.Escenario_Tipo_LetraEnVivo,
        StageBoxKind.NextSlide => Textos.Escenario_Tipo_Proxima,
        StageBoxKind.Clock => Textos.Escenario_Tipo_Hora,
        StageBoxKind.Timer => Textos.Escenario_Tipo_Cronometro,
        StageBoxKind.Countdown => Textos.Escenario_Tipo_CuentaRegresiva,
        StageBoxKind.SectionTimer => Textos.Escenario_Tipo_Temporizador,
        StageBoxKind.Notes => Textos.Escenario_Tipo_Notas,
        StageBoxKind.LiveName => Textos.Escenario_Tipo_Nombre,
        StageBoxKind.FixedText => Textos.Escenario_Tipo_TextoFijo,
        StageBoxKind.Overlay => Textos.Escenario_Tipo_Aviso,
        StageBoxKind.Mirror => Textos.Escenario_Tipo_Espejo,
        _ => kind.ToString(),
    };

    public static string NamePlateEnterName(NamePlateAnimation animation) => animation switch
    {
        NamePlateAnimation.Slide => Textos.Placas_Entrada_Deslizar,
        NamePlateAnimation.Rise => Textos.Placas_Entrada_Subir,
        NamePlateAnimation.Wipe => Textos.Placas_Entrada_Persiana,
        _ => Textos.Placas_Entrada_Aparecer,
    };

    public static string NamePlateExitName(NamePlateExit exit) => exit switch
    {
        NamePlateExit.Fade => Textos.Placas_Salida_Desvanecerse,
        NamePlateExit.Slide => Textos.Placas_Salida_Costado,
        NamePlateExit.Drop => Textos.Placas_Salida_Bajar,
        _ => Textos.Placas_Salida_Persiana,
    };

    public static string YouTubeErrorTitle(int code) => code switch
    {
        101 or 150 => Textos.YouTube_Reproductor_SoloDescargado,
        100 => Textos.YouTube_Reproductor_YaNoEsta,
        _ => Textos.YouTube_Reproductor_NoSePudo,
    };

    public static string YouTubeErrorExplain(int code) => code switch
    {
        101 or 150 => Textos.YouTube_Reproductor_ExplicaBloqueado,
        100 => Textos.YouTube_Reproductor_ExplicaNoExiste,
        _ => string.Format(Textos.YouTube_Reproductor_ExplicaOtro, code),
    };

    public static string LightCopyVideo(VideoStreamInfo video) =>
        string.Format(Textos.Medios_Liviana_Video, video.Width, video.Height, Math.Round(video.FrameRate));
}
