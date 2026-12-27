using Brushka.Windows.Agent.Connection;
using Brushka.Windows.Contracts.Channel;

namespace Brushka.Windows.Agent.Hosting;

internal sealed class AgentLifetime : IAgentLifetime, IDisposable
{
    private readonly IServiceLink _link;
    private readonly Action<int> _shutdown;

    private readonly CancellationTokenSource _stop = new();

    public AgentLifetime(IServiceLink link, Action<int> shutdown)
    {
        _link = link;
        _shutdown = shutdown;
    }

    public int ExitCode { get; private set; }

    public void SessionEnding()
    {
        ExitCode = AgentExitCodes.SessionEnding;
        _stop.Cancel();
    }

    public void Dispose() => _stop.Dispose();

    // Not ConfigureAwait(false): a failure has to surface on the calling thread, which is the UI thread.
    public async Task Run(string pipeName)
    {
        var end = await Task.Run(() => _link.Run(pipeName, _stop.Token));
        if (end != LinkEnd.NeverWelcomed)
            return;

        ExitCode = AgentExitCodes.NoChannel;
        _shutdown(ExitCode);
    }
}
