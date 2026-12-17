using System.IO;
using System.Text;
using EcclesiaCast.Core.Feedback;
using Serilog.Core;
using Serilog.Events;
using Serilog.Parsing;

namespace EcclesiaCast.Presentation.Services;

/// <summary>
/// Copies every error of the log, fatal ones included, to the
/// <see cref="ErrorJournal"/> that the usage summary reads. It takes the
/// sentence as written in the code and fills in only numbers and yes/no
/// values: any text (a path, a title, a message of Windows) stays as its name
/// between braces.
/// </summary>
public sealed class ErrorJournalSink(ErrorJournal journal, string version) : ILogEventSink
{
    public static string FilePath(string dataDir) => Path.Combine(dataDir, "logs", "errores-resumen.jsonl");

    public void Emit(LogEvent logEvent)
    {
        if (logEvent.Level < LogEventLevel.Error)
            return;

        journal.Add(new ErrorEntry(
            logEvent.Timestamp.LocalDateTime,
            logEvent.Level == LogEventLevel.Fatal,
            version,
            SafeMessage(logEvent),
            ErrorOrigin.Describe(logEvent.Exception)));
    }

    private static string SafeMessage(LogEvent logEvent)
    {
        var text = new StringBuilder();
        foreach (var token in logEvent.MessageTemplate.Tokens)
        {
            if (token is TextToken plain)
                text.Append(plain.Text);
            else if (token is PropertyToken gap
                     && logEvent.Properties.TryGetValue(gap.PropertyName, out var value)
                     && value is ScalarValue { Value: bool or int or long or Enum } scalar)
                text.Append(scalar.Value);
            else
                text.Append(token);
        }

        return text.ToString();
    }
}
