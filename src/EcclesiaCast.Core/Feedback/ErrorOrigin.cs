using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

namespace EcclesiaCast.Core.Feedback;

/// <summary>
/// What kind of failure an exception is and where in the code it happened, and
/// nothing else. Its message is left out on purpose: it often quotes a file, a
/// song or a folder with the person's name.
/// </summary>
public static partial class ErrorOrigin
{
    // The failure itself and the causes wrapped inside it.
    private const int MaxCauses = 3;

    // Besides the line that threw, how many of our own say how it got there.
    private const int MaxOwnFrames = 3;

    private const string Own = "EcclesiaCast.";

    public static IReadOnlyList<string> Describe(Exception? exception)
    {
        var lines = new List<string>();
        for (var depth = 0; exception is not null && depth < MaxCauses; depth++, exception = exception.InnerException)
        {
            var type = exception.GetType().FullName ?? exception.GetType().Name;
            // For an error that comes from Windows or the video card, the code is what tells them apart.
            if (exception is ExternalException)
                type += $" (0x{exception.HResult:X8})";
            lines.Add(depth == 0 ? $"Tipo: {type}" : $"Causa: {type}");

            var where = Where(exception.StackTrace);
            if (where.Length > 0)
                lines.Add($"En: {where}");
        }

        return lines;
    }

    /// <summary>
    /// The method that threw, then the closest ones of our own, each with its
    /// file name and line when known. The folders of the files are dropped.
    /// </summary>
    public static string Where(string? stackTrace)
    {
        var frames = new List<string>();
        var own = 0;
        var first = true;
        foreach (var line in (stackTrace ?? "").Split('\n'))
        {
            var match = FrameLine().Match(line.TrimEnd('\r'));
            if (!match.Success)
                continue;

            var method = match.Groups["method"].Value;
            var isOwn = method.StartsWith(Own, StringComparison.Ordinal);
            if (first || (isOwn && own < MaxOwnFrames))
            {
                var text = isOwn ? method[Own.Length..] : method;
                if (match.Groups["path"].Success)
                {
                    var path = match.Groups["path"].Value;
                    var file = path[(path.LastIndexOfAny(['\\', '/']) + 1)..];
                    text += $" ({file}:{match.Groups["line"].Value})";
                }

                frames.Add(text);
                if (isOwn)
                    own++;
            }

            first = false;
        }

        return string.Join(" < ", frames);
    }

    [GeneratedRegex(@"^\s*at (?<method>[^(]+)\(.*?\)(?: in (?<path>.+):line (?<line>\d+))?\s*$")]
    private static partial Regex FrameLine();
}
