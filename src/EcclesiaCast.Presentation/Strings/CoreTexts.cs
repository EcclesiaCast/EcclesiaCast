using EcclesiaCast.Core.Media;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Stage;

namespace EcclesiaCast.Presentation.Strings;

/// <summary>
/// The names and notices that Core keeps in Spanish (the Windows interface
/// reads them there), in the language of the program: one text per value.
/// </summary>
public static class CoreTexts
{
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
