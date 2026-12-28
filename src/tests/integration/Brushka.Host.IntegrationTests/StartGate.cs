using Microsoft.Extensions.Hosting;

namespace Brushka.Host.IntegrationTests;

// Replaces the console lifetime, because the host awaits its lifetime before it validates options and starts services.
internal sealed class StartGate : IHostLifetime
{
    private readonly TaskCompletionSource _opened = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public void Open() => _opened.SetResult();

    public Task WaitForStartAsync(CancellationToken cancellationToken) => _opened.Task.WaitAsync(cancellationToken);

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
