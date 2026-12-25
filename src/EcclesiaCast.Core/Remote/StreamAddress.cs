namespace EcclesiaCast.Core.Remote;

/// <summary>Where OBS or vMix runs, as seen from the program: it decides the host of the address to paste.</summary>
public enum StreamHost
{
    /// <summary>On this same PC: «localhost», which never changes.</summary>
    ThisPc,

    /// <summary>On another PC of the network, by this PC's name.</summary>
    ByName,

    /// <summary>On another PC of the network, by this PC's IP, for networks where the name is not found.</summary>
    ByIp,
}

public static class StreamAddress
{
    /// <summary>The page with the picture of the output window, exactly as the congregation sees it.</summary>
    public const string ScreenPath = "/salida/pantalla";

    /// <summary>
    /// The name another computer finds this one by. A Mac answers to its name
    /// only with «.local» behind; a Windows PC, as it is.
    /// </summary>
    public static string NetworkName(string machineName, bool mac) =>
        mac && !machineName.EndsWith(".local", StringComparison.OrdinalIgnoreCase)
            ? machineName + ".local"
            : machineName;

    /// <summary>The address to paste into OBS or vMix, with the PIN a browser source cannot type.</summary>
    public static string Build(StreamHost where, string machineName, string ip, int port, string path, string pin)
    {
        var host = where switch
        {
            StreamHost.ByName => machineName,
            StreamHost.ByIp => ip,
            _ => "localhost",
        };
        return $"http://{host}:{port}{path}?pin={pin}";
    }
}
