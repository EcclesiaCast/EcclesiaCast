using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Services;
using Serilog;

namespace EcclesiaCast.Platform.Windows;

/// <summary>
/// Saves PowerPoint decks as something else (a PDF, or a .pptx from an old
/// .ppt) using the copy of PowerPoint the church already has.
///
/// Nothing else in EcclesiaCast needs Office, and nothing here installs it:
/// if PowerPoint is not on the machine this says so and the operator exports
/// the deck to PDF themselves, which every version of PowerPoint can do.
/// Driving it through COM keeps the fidelity — fonts, animations flattened,
/// the church's own template — that any third-party reader would lose.
/// </summary>
public sealed class PowerPointConverter : IDeckConverter
{
    /// <summary>PowerPoint's own "save as PDF" format id.</summary>
    private const int PpSaveAsPdf = 32;

    /// <summary>PowerPoint's own "save as .pptx" format id.</summary>
    private const int PpSaveAsOpenXml = 24;

    /// <summary>Returns the PDF's path, or null when PowerPoint is not installed.</summary>
    public string? ToPdf(string deckPath, CancellationToken cancel = default) =>
        Convert([deckPath], PpSaveAsPdf, ".pdf", cancel)?[0];

    /// <summary>
    /// Turns old decks (.ppt, .pps) into .pptx in one go, with a single
    /// PowerPoint. One path per deck, null for the ones it could not convert;
    /// null altogether when PowerPoint is not installed. The files are
    /// temporary: whoever asked for them deletes them.
    /// </summary>
    public IReadOnlyList<string?>? ToPptx(IReadOnlyList<string> deckPaths, CancellationToken cancel = default) =>
        Convert(deckPaths, PpSaveAsOpenXml, ".pptx", cancel);

    /// <summary>
    /// One conversion at a time, whoever asks: they share one PowerPoint, and
    /// one finishing would turn macros back on, or close it, under the other.
    /// </summary>
    private static readonly DeckTurns Turns = new(DeckTurns.LongestDeck);

    private static Type? Program => Type.GetTypeFromProgID("PowerPoint.Application");

    public bool IsInstalled => Program is not null;

    private static string?[]? Convert(
        IReadOnlyList<string> deckPaths, int format, string extension, CancellationToken cancel) =>
        Turns.Run(deckPaths.Count, () => ConvertAlone(deckPaths, format, extension, cancel), cancel);

    private static string?[]? ConvertAlone(
        IReadOnlyList<string> deckPaths, int format, string extension, CancellationToken cancel)
    {
        if (Program is not { } type)
        {
            Log.Information("No hay PowerPoint instalado: la presentación no se puede convertir sola");
            return null;
        }

        object? application = null;
        object? presentations = null;
        object? macrosBefore = null;
        var converted = new string?[deckPaths.Count];

        var alreadyRunning = IsRunning();
        try
        {
            application = Activator.CreateInstance(type);
            if (application is null)
                return null;

            // A deck may carry macros, and converting it never needs them. If
            // they cannot be turned off, nothing is opened.
            macrosBefore = DisableMacros(application);

            presentations = Get(application, "Presentations");
            if (presentations is null)
                return null;

            // Cancelled half way: the ones already made are returned, so whoever asked can delete them.
            for (var i = 0; i < deckPaths.Count && !cancel.IsCancellationRequested; i++)
                converted[i] = SaveAs(presentations, deckPaths[i], format, extension);

            return converted;
        }
        catch (Exception ex) when (IsPowerPointFailure(ex))
        {
            Log.Warning(ex, "No se pudo usar PowerPoint");
            return converted;
        }
        finally
        {
            Release(presentations);
            if (application is not null)
            {
                // The one that answered may be the operator's own PowerPoint: as it was.
                RestoreMacros(application, macrosBefore);
                QuitIfIdle(application, alreadyRunning);
            }

            Release(application);
        }
    }

    /// <summary>Office's «msoAutomationSecurityForceDisable»: files opened by a program run no macros.</summary>
    private const int ForceDisableMacros = 3;

    /// <summary>Turns macros off for what is opened from here, and gives back what there was.</summary>
    internal static object? DisableMacros(object application)
    {
        var before = Get(application, "AutomationSecurity");
        Set(application, "AutomationSecurity", ForceDisableMacros);
        return before;
    }

    internal static void RestoreMacros(object application, object? before)
    {
        if (before is null)
            return;

        try
        {
            Set(application, "AutomationSecurity", before);
        }
        catch (Exception ex) when (IsPowerPointFailure(ex))
        {
            Log.Debug(ex, "No se pudo devolver la seguridad de macros de PowerPoint");
        }
    }

    private static void Set(object target, string name, object value) =>
        target.GetType().InvokeMember(name, BindingFlags.SetProperty, null, target, [value]);

    internal static string? SaveAs(object presentations, string deckPath, int format, string extension)
    {
        object? presentation = null;
        try
        {
            var target = Path.Combine(Path.GetTempPath(),
                $"ecclesiacast-{Path.GetFileNameWithoutExtension(deckPath)}-{Guid.NewGuid():N}{extension}");

            // ReadOnly, no window: the operator should never see PowerPoint
            // flash open in the middle of a service.
            presentation = Call(presentations, "Open", deckPath, true, false, false);
            if (presentation is null)
                return null;

            Call(presentation, "SaveAs", target, format, 0);

            return File.Exists(target) ? target : null;
        }
        catch (Exception ex) when (IsPowerPointFailure(ex))
        {
            Log.Warning(ex, "PowerPoint no pudo convertir {Path}", deckPath);
            return null;
        }
        finally
        {
            // Closed even when saving failed: a deck left open would keep PowerPoint running, unseen.
            Close(presentation);
            Release(presentation);
        }
    }

    private static void Close(object? presentation)
    {
        if (presentation is null)
            return;

        try
        {
            Call(presentation, "Close");
        }
        catch (Exception ex) when (IsPowerPointFailure(ex))
        {
            Log.Debug(ex, "PowerPoint no pudo cerrar la presentación");
        }
    }

    /// <summary>
    /// PowerPoint runs only once: the one that answers may be the one the
    /// operator already has open, with their work in it. It is closed only
    /// when no presentation is left open. A PowerPoint busy with a question of
    /// its own does not say how many it has: then only the one started from
    /// here is closed.
    /// </summary>
    internal static void QuitIfIdle(object application, bool alreadyRunning)
    {
        try
        {
            if (OpenDecks(application) is { } open ? open > 0 : alreadyRunning)
                return;

            Call(application, "Quit");
        }
        catch (Exception ex) when (IsPowerPointFailure(ex))
        {
            /* ya se fue */
        }
    }

    /// <summary>How many presentations PowerPoint has open; null when it does not say.</summary>
    private static int? OpenDecks(object application)
    {
        object? presentations = null;
        try
        {
            presentations = Get(application, "Presentations");
            return presentations is not null && Get(presentations, "Count") is int open ? open : null;
        }
        catch (Exception ex) when (IsPowerPointFailure(ex))
        {
            Log.Debug(ex, "PowerPoint no dijo cuántas presentaciones tiene abiertas");
            return null;
        }
        finally
        {
            Release(presentations);
        }
    }

    private static bool IsRunning()
    {
        var running = Process.GetProcessesByName("POWERPNT");
        foreach (var process in running)
            process.Dispose();
        return running.Length > 0;
    }

    /// <summary>Called by name, PowerPoint's own errors arrive wrapped in a TargetInvocationException.</summary>
    private static bool IsPowerPointFailure(Exception ex) =>
        ex is COMException or TargetInvocationException or MissingMethodException or InvalidCastException;

    private static object? Get(object target, string name) =>
        target.GetType().InvokeMember(name, BindingFlags.GetProperty, null, target, null);

    private static object? Call(object target, string name, params object[] arguments) =>
        target.GetType().InvokeMember(name, BindingFlags.InvokeMethod, null, target, arguments);

    private static void Release(object? com)
    {
        if (com is not null && Marshal.IsComObject(com))
            Marshal.FinalReleaseComObject(com);
    }
}
