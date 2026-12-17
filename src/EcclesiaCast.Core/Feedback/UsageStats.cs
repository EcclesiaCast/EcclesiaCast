using System.Globalization;
using System.Text;
using EcclesiaCast.Core.Abstractions;

namespace EcclesiaCast.Core.Feedback;

/// <summary>
/// The few numbers that say how much the program is used: how many times it
/// was opened and for how long. They stay on this computer; they only leave
/// inside a comment, when the person ticks «Adjuntar el resumen de uso» and
/// has seen the text first. No song, name or file of the library is in it.
/// </summary>
public sealed class UsageStats(ISettingsStore settings, Func<DateTime>? now = null)
{
    private const string IdKey = "usage.id";
    private const string FirstKey = "usage.first";
    private const string OpensKey = "usage.opens";
    private const string MinutesKey = "usage.minutes";

    private readonly Func<DateTime> _now = now ?? (() => DateTime.Now);

    public int Opens => ReadInt(OpensKey);

    /// <summary>
    /// A total of more than ten years is the leftover of a failure of 1.6.0
    /// (some 1.065 million minutes added at once), so it starts again.
    /// </summary>
    public int Minutes => ReadInt(MinutesKey) is var total and <= 10 * 365 * 24 * 60 ? total : 0;

    public void RecordStart()
    {
        if (string.IsNullOrEmpty(settings.Get(IdKey)))
            settings.Set(IdKey, Guid.NewGuid().ToString("N")[..12]);
        if (string.IsNullOrEmpty(settings.Get(FirstKey)))
            settings.Set(FirstKey, _now().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        settings.Set(OpensKey, (Opens + 1).ToString(CultureInfo.InvariantCulture));
    }

    public void AddMinutes(int minutes)
    {
        if (minutes > 0)
            settings.Set(MinutesKey, (Minutes + minutes).ToString(CultureInfo.InvariantCulture));
    }

    /// <summary>The text that travels with a comment.</summary>
    public string BuildSummary(
        string version, string system, ComputerInfo computer, int sessionMinutes,
        bool lastRunCrashed, IReadOnlyList<ErrorEntry> recentErrors, string systemLabel = "Windows")
    {
        var text = new StringBuilder();
        text.AppendLine("Resumen de uso de EcclesiaCast");
        text.AppendLine($"Instalación (código al azar): {settings.Get(IdKey) ?? "-"}");
        text.AppendLine($"Versión: {version}");
        text.AppendLine($"{systemLabel}: {system}");
        foreach (var line in computer.Lines())
            text.AppendLine(line);
        text.AppendLine($"Se abrió por primera vez: {settings.Get(FirstKey) ?? "-"}");
        text.AppendLine($"Veces que se abrió: {Opens}");
        text.AppendLine($"Minutos de uso (sin contar esta sesión): {Minutes}");
        text.AppendLine($"Minutos de esta sesión: {sessionMinutes}");
        text.AppendLine($"La vez anterior se cerró mal: {(lastRunCrashed ? "SÍ" : "no")}");
        text.AppendLine(recentErrors.Count == 0
            ? "Errores recientes: ninguno"
            : $"Errores recientes ({recentErrors.Count}):");
        foreach (var line in recentErrors.SelectMany(ErrorJournal.Format))
            text.AppendLine($"  {line}");
        return text.ToString().TrimEnd();
    }

    private int ReadInt(string key) =>
        int.TryParse(settings.Get(key), NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) ? value : 0;
}
