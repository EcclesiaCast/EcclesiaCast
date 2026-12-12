namespace EcclesiaCast.Presentation.Platform;

/// <summary>
/// The texts that name the computer's own sound, once for each system. A
/// screen never says «Windows» on a Mac: its view model asks here. (The
/// names of keys are <see cref="KeyNames"/>' job.)
/// </summary>
public static class SystemTexts
{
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
