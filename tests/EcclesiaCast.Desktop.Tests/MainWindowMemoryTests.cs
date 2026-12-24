using System.Runtime.CompilerServices;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>
/// A main window that was closed is freed. It was not (review of batch 28v):
/// the suite kept the more than three hundred it opens, some 12 GB, and the
/// computer slowed down until the ten-minute limit cut the run in any test.
/// </summary>
[Collection("Programa")]
public sealed class MainWindowMemoryTests
{
    [AvaloniaFact]
    public void A_closed_main_window_and_its_view_model_are_freed()
    {
        // The last one may still be held by what Avalonia remembers (the
        // focus, the last thing drawn): what matters is that they don't pile up.
        var left = Enumerable.Range(0, 4).Select(_ => OpenAndClose()).ToList();

        Collect();

        Assert.True(left.Count(w => w.Window.IsAlive) <= 1, "windows left: " + left.Count(w => w.Window.IsAlive));
        Assert.True(left.Count(w => w.Vm.IsAlive) <= 1, "view models left: " + left.Count(w => w.Vm.IsAlive));
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (WeakReference Window, WeakReference Vm) OpenAndClose()
    {
        using var open = new MainWindowTests.OpenWindow();
        return (new WeakReference(open.Window), new WeakReference(open.Vm));
    }

    private static void Collect()
    {
        for (var i = 0; i < 3; i++)
        {
            Dispatcher.UIThread.RunJobs();
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }
    }
}
