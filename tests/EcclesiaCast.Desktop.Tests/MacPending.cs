namespace EcclesiaCast.Desktop.Tests;

/// <summary>
/// What the WPF screens say since 1.6.x (merged into the Mac's line on
/// 17/12/2026) and since 1.7.0 (merged on 24/12/2026, batch 28w) that the
/// Avalonia screens do not have yet. The tests that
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
        // El menú: la Multivista ya está, pero sin la celda de OBS (la Mac no tiene la página de
        // «/salida» adentro del programa), así que su fila se llama «Multivista (público y
        // escenario)…» y su ayuda no nombra OBS. Sale de acá cuando la transmisión se vea.
        "Multivista (público, escenario y OBS)…",

        // 1.7.0, para la tanda 28x (docs/plan-mac.md): la ventana del anuncio con QR y sus puertas.
        "Nuevo anuncio con QR…",
        "Nuevo anuncio con QR",
        "Nuevo anuncio con QR: un título, un texto corto y un código QR grande",
        "Anuncio con QR",
        "➕ QR",

        // 1.7.0: A− y A+ del versículo en vivo.
        "A−",
        "A+",
        "Achicar la letra del versículo en vivo",
        "Achica la letra del versículo en vivo, sin tocar el tema.",
        "Tamaño de la letra del versículo",
        "El tamaño de la letra del versículo, comparado con el del tema de la Biblia.",
        "Agrandar la letra del versículo en vivo",
        "Agranda la letra del versículo en vivo, sin tocar el tema.",

        // 1.7.0: lo que suma la pestaña Placas (el QR, la vista previa y el tamaño de esa placa).
        "Opcional: uno de tus logos, o una imagen, un GIF o un video corto de la computadora (el video va en bucle y sin sonido). Con QR",
        "La dirección que abre el código QR (tu Instagram, tu página).",
        "Vista previa",
        "Tamaño de la placa",
        "El tamaño de esta placa sola, sin cambiar su estilo.",
    ];

    /// <summary>
    /// Texts of one window of 1.7.0 only. They are kept apart because some are
    /// words any window can say («Ancho», «Canciones»): elsewhere they are
    /// still asked for.
    /// </summary>
    private static readonly Dictionary<string, string[]> InWindow = new()
    {
        // «Destacar» (Ctrl+B), and the help that names the asterisks.
        ["SongEditorWindow"] =
        [
            "Cada párrafo es una diapositiva: separá las diapositivas con una línea en blanco.",
            "Destacar",
            "Pone las palabras elegidas entre asteriscos, para proyectarlas con la segunda letra del tema (Ctrl+B).",
        ],
        // Pantallas → «Pantalla LED», and the page «Canciones».
        ["SettingsWindow"] =
        [
            "Pantalla LED",
            "Las controladoras de pantallas LED reciben 1920×1080",
            "Una LED vertical (por ejemplo 768×1152) se escribe igual",
            "Ajustar",
            "La salida y la pantalla del escenario tienen cada una su área y su forma",
            "La imagen ocupa sólo una parte de esta salida",
            "Ancho", "Alto", "Desde la izquierda", "Desde arriba", "Dónde va",
            "Elegí dónde empieza la pantalla LED dentro de la salida",
            "Un borde rojo, las esquinas y un círculo",
            "Con el patrón en la pantalla, ajustá los números",
            "Canciones",
            "Diapositivas que el programa suma solo a cada canción al abrirla.",
            "Empezar cada canción con una diapositiva del título y el autor",
            "Con el tema de la canción. Si no tiene autor, sólo el título.",
            "Terminar cada canción con una diapositiva vacía (sólo el fondo)",
            "Para dejar el fondo sin letra al terminar de cantar",
        ],
    };

    /// <summary>
    /// The named controls of a WPF window its Avalonia pair does not have yet:
    /// the bar that tells the shape a designer draws in, and the box that takes
    /// that shape (1.7.0, tanda U).
    /// </summary>
    public static readonly string[] Fields = ["DesignShapeBar ShapeBar", "AspectFitBox BigBox"];

    /// <summary>
    /// True for a text of 1.6.x the Mac does not show yet. A «TabQuick: …»
    /// in front (how some tests name where it is) is left aside.
    /// </summary>
    public static bool Has(string text) => Has(text, Texts);

    /// <summary>The same, for a text of <paramref name="window"/>.</summary>
    public static bool Has(string text, string window) =>
        Has(text) || (InWindow.TryGetValue(window, out var own) && Has(text, own));

    private static bool Has(string text, string[] texts)
    {
        var plain = string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        if (plain.StartsWith("Tab", StringComparison.Ordinal) && plain.IndexOf(": ", StringComparison.Ordinal) is > 0 and var colon)
            plain = plain[(colon + 2)..];

        return texts.Any(t => plain == t || (t.Length >= 16 && plain.StartsWith(t, StringComparison.Ordinal)));
    }
}
