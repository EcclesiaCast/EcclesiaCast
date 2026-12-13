using System.Text;

namespace EcclesiaCast.Presentation.Strings;

/// <summary>
/// Makes the pseudo-language of a Spanish text: every letter with an accent,
/// between brackets, and about 30 % longer, as German or Portuguese can be.
/// On a screen drawn with it, a text that was cut shows no closing «]», and
/// one left written by hand shows without accents. What is between { } (the
/// places of a number or a name) stays as it is.
/// </summary>
public static class PseudoLanguage
{
    private const string Plain = "abcdeghiklnorstuwxyzABCDEGHIKLNORSTUWXYZ";
    private const string Accented = "ãƀçđëĝĥïķľñõŕšţüŵẋýžÃƁÇĐËĜĤÏĶĽÑÕŔŠŢÜŴẊÝŽ"; // no se traduce

    public static string Of(string text)
    {
        var result = new StringBuilder("[", text.Length * 2);
        var braces = 0;
        foreach (var c in text)
        {
            if (c == '{')
                braces++;
            else if (c == '}' && braces > 0)
                braces--;

            var at = braces == 0 ? Plain.IndexOf(c) : -1;
            result.Append(at >= 0 ? Accented[at] : c);
        }

        // 30 % longer, at least a little: «~» in groups, as a word would be.
        var extra = Math.Max(2, (int)Math.Ceiling(text.Length * 0.3));
        result.Append(' ').Append('~', extra).Append(']');
        return result.ToString();
    }
}
