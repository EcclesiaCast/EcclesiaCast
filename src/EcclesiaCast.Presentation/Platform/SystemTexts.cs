namespace EcclesiaCast.Presentation.Platform;

/// <summary>
/// The texts that name something of the computer itself (its sound, its
/// menu bar, where a program that is already open waits), once for each
/// system. A screen never says «Windows» on a Mac: it asks here. (The names
/// of keys are <see cref="KeyNames"/>' job.)
/// </summary>
public static class SystemTexts
{
    /// <summary>
    /// The last row of the program's menu on a Mac (⌘Q), where every Mac
    /// program has it. Windows has «Salir» in Archivo instead.
    /// </summary>
    public const string MacQuitRow = "Salir de EcclesiaCast";

    /// <summary>
    /// A second copy was opened over the same library and the first one could
    /// not be brought to the front: where to look for it.
    /// </summary>
    public static string AlreadyOpen(PlatformSystem system) => system == PlatformSystem.Mac
        ? "EcclesiaCast ya está abierto. Buscalo en el Dock."
        : "EcclesiaCast ya está abierto. Buscalo en la barra de tareas.";

    /// <summary>The help of «Reiniciar el sonido»: the menu and Ajustes.</summary>
    public static string RestartSound(PlatformSystem system) => system == PlatformSystem.Mac
        ? "Si no suena nada después de cambiar la salida de audio de la Mac (parlantes, auriculares, "
          + "Bluetooth): vuelve a abrir el sonido de la música y de los videos, en el mismo lugar."
        : "Si no suena nada después de cambiar la salida de audio de Windows (parlantes, auriculares, "
          + "Bluetooth): vuelve a abrir el sonido de la música y de los videos, en el mismo lugar. "
          + "Los videos de YouTube siguen solos la salida de Windows.";

    /// <summary>The help of the volume under the LIVE: what it moves and what it leaves alone.</summary>
    public static string ProgramVolume(PlatformSystem system) => system == PlatformSystem.Mac
        ? "Volumen de todo lo que suena en EcclesiaCast: videos y la música. No toca el volumen de la Mac. "
          + "El de un video solo se cambia en sus Propiedades."
        : "Volumen de todo lo que suena en EcclesiaCast: videos, YouTube y la música. No toca el volumen de Windows. "
          + "El de un video solo se cambia en sus Propiedades.";
}
