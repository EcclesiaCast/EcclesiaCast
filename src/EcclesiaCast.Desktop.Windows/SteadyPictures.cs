using Serilog;

namespace EcclesiaCast.Desktop.Windows;

/// <summary>
/// Keeps taking the pictures of a window when the video card is reset (its
/// driver was updated, the computer slept): the window is still there, so they
/// are taken again on the new device, and the last one stays on the screen
/// meanwhile. The card may take a while to come back: it is tried until it does.
/// Everything here happens on the UI thread but the notice that they were lost.
/// </summary>
/// <param name="take">Starts taking pictures; what it is given is called, on any thread, when they are lost.</param>
/// <param name="post">Runs something on the UI thread.</param>
/// <param name="pause">The wait before each new try.</param>
internal sealed class SteadyPictures<T>(Func<Action, T> take, Action<Func<Task>> post, Func<Task> pause) : IDisposable
    where T : class, IDisposable
{
    private bool _disposed;

    /// <summary>What takes the pictures now; null while the card is away.</summary>
    public T? Current { get; private set; }

    /// <summary>The first time: what fails here is for whoever asked.</summary>
    public void Start()
    {
        T? taken = null;
        taken = take(() => post(() => AgainAsync(taken)));
        Current = taken;
    }

    private async Task AgainAsync(T? lost)
    {
        // Lost while it was being replaced, or after it was: already seen to.
        if (_disposed || Current is null || !ReferenceEquals(Current, lost))
            return;

        Current.Dispose();
        Current = null;

        var told = false;
        while (true)
        {
            await pause();
            if (_disposed)
                return;

            try
            {
                Start();
                Log.Information("La imagen de la ventana volvió");
                return;
            }
            catch (Exception ex)
            {
                if (!told)
                    Log.Warning(ex, "Todavía no se puede volver a tomar la imagen de la ventana; se sigue probando");
                told = true;
            }
        }
    }

    public void Dispose()
    {
        _disposed = true;
        Current?.Dispose();
        Current = null;
    }
}
