using EcclesiaCast.Presentation.Strings;

namespace EcclesiaCast.Desktop;

/// <summary>
/// What the Mac does not have yet (docs/plan-mac.md, sections 12 and 21), as
/// Ayuda → «Qué falta en Mac» tells it. This is the only list: whoever ports
/// one of these takes its line out (and its two texts, «Falta.…», of
/// Textos.resx). MissingOnMacTests fails while a part already ported is still
/// listed here.
/// </summary>
internal static class MissingOnMac
{
    /// <summary>One thing that is not there; <paramref name="Id"/> names it in the tests and in Textos.</summary>
    public sealed record Item(string Id, string Title, string Detail);

    public sealed record Group(string Title, IReadOnlyList<Item> Items);

    /// <summary>Read each time, in the program's language.</summary>
    public static IReadOnlyList<Group> Groups =>
    [
        new(Textos.Falta_Grupo_Todavia,
        [
            new("PowerPoint", Textos.Falta_PowerPoint_Titulo, Textos.Falta_PowerPoint_Detalle),
            new("Web", Textos.Falta_Web_Titulo, Textos.Falta_Web_Detalle),
            new("Capturar", Textos.Falta_Capturar_Titulo, Textos.Falta_Capturar_Detalle),
            new("EnVentana", Textos.Falta_EnVentana_Titulo, Textos.Falta_EnVentana_Detalle),
            new("YouTube", Textos.Falta_YouTube_Titulo, Textos.Falta_YouTube_Detalle),
            new("Frase", Textos.Falta_Frase_Titulo, Textos.Falta_Frase_Detalle),
            new("Teclas", Textos.Falta_Teclas_Titulo, Textos.Falta_Teclas_Detalle),
            new("Seguir", Textos.Falta_Seguir_Titulo, Textos.Falta_Seguir_Detalle),
            new("Ortografia", Textos.Falta_Ortografia_Titulo, Textos.Falta_Ortografia_Detalle),
        ]),
        new(Textos.Falta_Grupo_Nuevo,
        [
            new("Sermones", Textos.Falta_Sermones_Titulo, Textos.Falta_Sermones_Detalle),
            new("Biblia", Textos.Falta_Biblia_Titulo, Textos.Falta_Biblia_Detalle),
            new("Multivista", Textos.Falta_Multivista_Titulo, Textos.Falta_Multivista_Detalle),
            new("VerAntes", Textos.Falta_VerAntes_Titulo, Textos.Falta_VerAntes_Detalle),
            new("Atajos", Textos.Falta_Atajos_Titulo, Textos.Falta_Atajos_Detalle),
            new("Cuenta", Textos.Falta_Cuenta_Titulo, Textos.Falta_Cuenta_Detalle),
            new("Transmision", Textos.Falta_Transmision_Titulo, Textos.Falta_Transmision_Detalle),
            new("Placas", Textos.Falta_Placas_Titulo, Textos.Falta_Placas_Detalle),
            new("Medios", Textos.Falta_Medios_Titulo, Textos.Falta_Medios_Detalle),
            new("Fondos", Textos.Falta_Fondos_Titulo, Textos.Falta_Fondos_Detalle),
            new("Copias", Textos.Falta_Copias_Titulo, Textos.Falta_Copias_Detalle),
            new("Ventana", Textos.Falta_Ventana_Titulo, Textos.Falta_Ventana_Detalle),
            new("Detalles", Textos.Falta_Detalles_Titulo, Textos.Falta_Detalles_Detalle),
        ]),
    ];
}
