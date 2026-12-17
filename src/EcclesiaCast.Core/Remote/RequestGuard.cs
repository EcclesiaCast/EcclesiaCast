using System.Net;
using System.Net.Sockets;

namespace EcclesiaCast.Core.Remote;

/// <summary>
/// Keeps a web page of somebody else from talking to the local server through
/// the browser of someone on the network. Three checks on what the browser says
/// about itself and cannot be talked out of saying truthfully by the page.
/// </summary>
public static class RequestGuard
{
    /// <summary>
    /// The «Host» must be an address, «localhost» or this PC's name (with or
    /// without «.local»). A domain that somebody points at this PC is refused.
    /// </summary>
    public static bool IsAllowedHost(string? host, IReadOnlyCollection<string> machineNames)
    {
        if (string.IsNullOrWhiteSpace(host))
            return false;

        string name;
        var port = string.Empty;
        if (host.StartsWith('['))
        {
            var close = host.IndexOf(']');
            if (close < 0)
                return false;

            name = host[1..close];
            port = host[(close + 1)..];
            if (!IPAddress.TryParse(name, out var six) || six.AddressFamily != AddressFamily.InterNetworkV6)
                return false;

            return IsPortSuffix(port);
        }

        var colon = host.IndexOf(':');
        name = colon < 0 ? host : host[..colon];
        port = colon < 0 ? string.Empty : host[colon..];
        if (!IsPortSuffix(port))
            return false;

        // Only the dotted form: «IPAddress» also reads «1234» as an address.
        if (name.Count(c => c == '.') == 3 && IPAddress.TryParse(name, out _))
            return true;

        name = name.TrimEnd('.');
        if (name.Equals("localhost", StringComparison.OrdinalIgnoreCase))
            return true;

        if (name.EndsWith(".local", StringComparison.OrdinalIgnoreCase))
            name = name[..^6];

        // A browser writes a name with accents or «ñ» in its «xn--» form.
        var idn = new System.Globalization.IdnMapping();
        return machineNames.Any(machine =>
            name.Equals(machine, StringComparison.OrdinalIgnoreCase)
            || name.Equals(Ascii(idn, machine), StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// No «Origin» (a plain page load, OBS, a program that is not a browser) or
    /// one that is this very server: the same address and port as «Host».
    /// </summary>
    public static bool IsSameOrigin(string? origin, string? host)
    {
        if (origin is null)
            return true;

        const string scheme = "http://";
        return host is not null
            && origin.StartsWith(scheme, StringComparison.OrdinalIgnoreCase)
            && origin[scheme.Length..].Equals(host, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// «application/json», with or without parameters. A page of another site
    /// cannot send it without asking first (CORS), and this server never says yes.
    /// </summary>
    public static bool IsJson(string? contentType) =>
        contentType is not null
        && contentType.Split(';')[0].Trim().Equals("application/json", StringComparison.OrdinalIgnoreCase);

    private static bool IsPortSuffix(string suffix) =>
        suffix.Length == 0
        || (suffix.Length > 1 && suffix[0] == ':' && suffix.Skip(1).All(char.IsAsciiDigit));

    private static string Ascii(System.Globalization.IdnMapping idn, string name)
    {
        try { return idn.GetAscii(name); }
        catch (ArgumentException) { return name; }
    }
}
