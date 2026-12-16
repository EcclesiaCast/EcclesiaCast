using EcclesiaCast.Core.Remote;

namespace EcclesiaCast.Core.Tests.Remote;

public class LatestOnlyQueueTests
{
    [Fact]
    public async Task Of_the_waiting_requests_of_a_caller_only_the_newest_runs()
    {
        var queue = new LatestOnlyQueue();
        var busy = new TaskCompletionSource<int>();

        var running = queue.RunAsync("a", () => busy.Task);
        var replaced = queue.RunAsync("a", () => Task.FromResult(2));
        var otherCaller = queue.RunAsync("b", () => Task.FromResult(3));
        var newest = queue.RunAsync("a", () => Task.FromResult(4));
        Assert.False(otherCaller.IsCompleted);

        busy.SetResult(1);

        Assert.Equal((true, 1), await running);
        Assert.Equal((false, 0), await replaced);
        Assert.Equal((true, 3), await otherCaller);
        Assert.Equal((true, 4), await newest);
    }
}
