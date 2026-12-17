using System.Windows.Threading;

namespace EcclesiaCast.App.Platform;

/// <summary>The WPF thread of the program, behind <see cref="IUiDispatcher"/>.</summary>
public sealed class WpfUiDispatcher(Dispatcher dispatcher) : IUiDispatcher
{
    public bool CheckAccess() => dispatcher.CheckAccess();

    public void Post(Action action) => dispatcher.BeginInvoke(action);

    public void Post(Action action, UiPriority priority) => dispatcher.BeginInvoke(ToWpf(priority), action);

    public Task InvokeAsync(Action action) => dispatcher.InvokeAsync(action).Task;

    public Task<T> InvokeAsync<T>(Func<T> function) => dispatcher.InvokeAsync(function).Task;

    public Task<T> InvokeAsync<T>(Func<T> function, UiPriority priority) =>
        dispatcher.InvokeAsync(function, ToWpf(priority)).Task;

    private static DispatcherPriority ToWpf(UiPriority priority) => priority switch
    {
        UiPriority.Loaded => DispatcherPriority.Loaded,
        UiPriority.Background => DispatcherPriority.Background,
        _ => DispatcherPriority.Normal,
    };
}
