namespace Brushka.Windows.UnitTests.Support;

// Real time limits, so that a test that waits for something that never comes fails instead of hanging.
internal static class Waiting
{
    private static readonly TimeSpan _limit = TimeSpan.FromSeconds(5);

    public static async Task Until(Func<bool> condition)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(TestContext.CurrentContext.CancellationToken);
        limit.CancelAfter(_limit);
        while (!condition())
            await Task.Delay(TimeSpan.FromMilliseconds(5), limit.Token);
    }

    public static async Task<T> Next<T>(IAsyncEnumerator<T> values)
    {
        var token = TestContext.CurrentContext.CancellationToken;
        var moved = await values.MoveNextAsync().AsTask().WaitAsync(_limit, token);
        moved.ShouldBeTrue();
        return values.Current;
    }
}
