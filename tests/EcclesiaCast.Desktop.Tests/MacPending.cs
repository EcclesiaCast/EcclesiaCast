namespace EcclesiaCast.Desktop.Tests;

/// <summary>
/// What the WPF screens say since 1.6.x (merged into the Mac's line on
/// 17/12/2026) that the Avalonia screens do not have yet. The tests that
/// compare a Mac screen with its WPF one leave these texts out, so they keep
/// guarding everything else; each one goes away from here when its part is
/// ported (the list is in the report of that merge and in docs/plan-mac.md).
/// This list only goes down.
/// </summary>
internal static class MacPending
{
    /// <summary>Whole texts (short ones), and the start of the long ones.</summary>
    private static readonly string[] Texts =
    [
        // Importar canciones: PowerPoint.
        "Traer canciones", "¿De dónde querés traer las canciones?", "PowerPoint",
        "Podés elegir varias presentaciones a la vez",
        "Cada presentación es una canción y cada diapositiva, un párrafo.", "Ver cómo quedó la canción",
        // Ajustes: los atajos y el nombre de la iglesia.
        "Atajos", "Dale una tecla a lo que usás seguido.", "Tocá y apretá la tecla que quieras",
        "Sacarle el atajo", "Si querés, podés escribir el nombre de tu iglesia.",
        // Buscar canciones en internet: el himnario.
        "Escribí el nombre, el artista, una frase de la letra o el número de un himno", "✓ Importada",
        // Biblia: tarjetas o lectura.
        "Cambiar cómo se ven los versículos", "▦ Tarjetas ⇄", "📖 Lectura ⇄",
        // Herramientas de texto: 📡 y las placas nuevas.
        "📡 Sale en la transmisión (OBS / vMix)", "Destildado, el texto rápido se ve en el proyector",
        "Destildado, el aviso se ve en el proyector", "Etiqueta", "Etiqueta de la placa",
        "La línea chica («Ministerio de alabanza»", "Enlace QR", "Enlace del código QR",
        "La dirección que abre el código QR", "Colores, tamaño del recuadro, letras, lugar",
        "Cómo se ve la placa y cómo se mueve.", "Limpiar", "Limpiar lo escrito en la placa",
        "Vacía el nombre, el cargo y la imagen.", "Esta placa sólo en la transmisión",
        "Se ve sólo en OBS o vMix: el proyector no cambia.", "Arrastralas para ordenarlas.",
        "Todas sólo en la transmisión", "Ninguna placa sale en el proyector", "Editar", "Subir", "Bajar",
        "Editar la placa", "Cargar esta placa arriba para cambiarla", "sólo OBS",
        // La barra de arriba.
        "Achicar la barra de arriba",
        // Las diapositivas: ver antes de proyectar y los sermones.
        "Agregar una diapositiva al final (en un sermón", "Elegí una canción o buscá un pasaje bíblico",
        "Ver antes de proyectar", "Prendido: un clic en una diapositiva sólo la muestra en PREVIEW",
        // La barra de medios.
        "📡 en transmisión", "Tildado, las imágenes y videos de esta pestaña salen en OBS", "Brillo",
        "Brillo de los medios de la pestaña", "Oscurece (menos) o aclara (más) el medio",
        "Volver al brillo de siempre (0)", "Carrusel: con un clic en un medio", "Esta pestaña sale en la transmisión",
        "Ancho de las pestañas de medios", "Arrastrá para cambiar el ancho de las pestañas.", "Cuenta regresiva",
        "La cuenta regresiva antes de la reunión",
        // Canciones: la sección de sermones.
        "Presentaciones y sermones:", "Sermones", "➕ Nuevo", "Nueva presentación o sermón", "Editar lo elegido",
        "Eliminar lo elegido", "Buscar por título, artista o texto", "Editar diapositivas", "Cambiar el nombre…",
        "Diseño del sermón…", "Retocar el diseño del sermón…", "Duplicar", "Eliminar", "Todavía no hay sermones.",
        "Nada con eso.",
        // El menú.
        "Buscar archivos que faltan…", "Nueva presentación o sermón…", "Importar canciones desde PowerPoint…",
        "Multivista (público, escenario y OBS)…", "La Biblia en su propia sección", "Libros de la Biblia con colores",
        "Ocultar la grilla de Versículos con la lectura abierta",
    ];

    /// <summary>
    /// The menu rows whose help speaks of something of 1.6.x the Mac does not
    /// have yet («y sus transiciones»): there the Mac's help says what it does.
    /// </summary>
    public static bool HelpDiffers(string header) => header is "Estilos de la transmisión…";

    /// <summary>
    /// True for a text of 1.6.x the Mac does not show yet. A «TabQuick: …»
    /// in front (how some tests name where it is) is left aside.
    /// </summary>
    public static bool Has(string text)
    {
        var plain = string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        if (plain.StartsWith("Tab", StringComparison.Ordinal) && plain.IndexOf(": ", StringComparison.Ordinal) is > 0 and var colon)
            plain = plain[(colon + 2)..];

        return Texts.Any(t => plain == t || (t.Length >= 16 && plain.StartsWith(t, StringComparison.Ordinal)));
    }
}
