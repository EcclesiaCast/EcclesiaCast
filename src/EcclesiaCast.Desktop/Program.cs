using System.Runtime.InteropServices;
using Avalonia;
using EcclesiaCast.Core.Feedback;
using EcclesiaCast.Presentation.Services;
using Serilog;

namespace EcclesiaCast.Desktop;

/// <summary>
/// The Avalonia program: for now the test program of the Mac plan (the
/// operator's window is provisional, batch 19 brings the real one). The log
/// goes to the data folder, as on Windows: logs/ecclesiacast-AAAAMMDD.log.
/// </summary>
public static class Program
{
    [STAThread]
    public static int Main(string[] args) => Run(args, SystemParts.None);

    /// <summary>The whole program, with what the project of this system adds (EcclesiaCast.Desktop.Windows).</summary>
    public static int Run(string[] args, SystemParts parts)
    {
        App.Parts = parts;

        // A test edition that cannot use its own folder says so and ends: no
        // folder, log or library is touched.
        Services.TestEdition.Start();
        if (Services.TestEdition.Refusal is { } refusal)
        {
            App.Refusal = refusal;
            BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
            return 1;
        }

        var paths = DesktopPlatform.SystemPaths;

        // One copy per library, before the log and the library are touched
        // (plan, section 13). A second one brings the first to the front and
        // goes; if it cannot, it says where the first one is.
        using var library = TakeLibrary(paths.DataFolder, parts, TimeSpan.FromSeconds(1.5));
        if (library is null)
        {
            // On Windows the project of the system looks for it (the WPF one
            // writes no process number); on a Mac, by that number.
            var first = DataFolderLock.Owner(paths.DataFolder);
            if (parts.BringOtherCopy is { } bring
                    ? bring(first)
                    : first is { } id && EcclesiaCast.Platform.Mac.MacOtherCopy.BringToFront(id))
                return 0;

            App.AlreadyOpen = true;
            return BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
        }

        Directory.CreateDirectory(Path.Combine(paths.DataFolder, "logs"));

        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Debug()
            .WriteTo.File(
                Path.Combine(paths.DataFolder, "logs", "ecclesiacast-.log"),
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: 14)
            // Errors also go, without names of files or songs, to what the usage summary reads.
            .WriteTo.Sink(
                new ErrorJournalSink(new ErrorJournal(ErrorJournalSink.FilePath(paths.DataFolder)), AppInfo.Version),
                Serilog.Events.LogEventLevel.Error)
            .CreateLogger();

        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            Log.Fatal(e.ExceptionObject as Exception, "Error sin atrapar (el programa se cierra: {Terminating})", e.IsTerminating);
            Log.CloseAndFlush();
        };
        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            Log.Error(e.Exception, "Error en una tarea");
            e.SetObserved();
        };

        Log.Information("EcclesiaCast (Avalonia, programa de prueba) arranca, versión {Version}",
            EcclesiaCast.Presentation.Services.AppInfo.Version);
        Log.Information("Sistema: {Os} ({Arch}), .NET {Runtime}",
            RuntimeInformation.OSDescription, RuntimeInformation.ProcessArchitecture, Environment.Version);
        Log.Information("Carpeta de datos: {Folder}; programa en {Base}; lo que viene con el programa en {Bundled}",
            paths.DataFolder, AppContext.BaseDirectory, paths.BundledFolder);

        try
        {
            return BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
        }
        catch (Exception ex)
        {
            Log.Fatal(ex, "El programa se cerró por un error");
            return 1;
        }
        finally
        {
            Log.Information("EcclesiaCast se cierra");
            Log.CloseAndFlush();
        }
    }

    /// <summary>The data folder for this copy alone, or null when another one, of either interface, has it.</summary>
    internal static IDisposable? TakeLibrary(string dataFolder, SystemParts parts, TimeSpan wait)
    {
        IDisposable? mark = null;
        if (parts.LibraryLock is { } take && (mark = take(dataFolder, wait)) is null)
            return null;

        if (DataFolderLock.TryTake(dataFolder, wait, Environment.ProcessId) is { } folder)
            return new TakenLibrary(folder, mark);

        mark?.Dispose();
        return null;
    }

    private sealed class TakenLibrary(DataFolderLock folder, IDisposable? mark) : IDisposable
    {
        public void Dispose()
        {
            folder.Dispose();
            mark?.Dispose();
        }
    }

    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>()
            .UsePlatformDetect()
            // Avalonia would add «Hide», «Quit»… in English to the program's
            // menu of a Mac: the program puts its own rows there (MacMenuBar).
            .With(new MacOSPlatformOptions { DisableDefaultApplicationMenuItems = true })
            .LogToTrace();
}
