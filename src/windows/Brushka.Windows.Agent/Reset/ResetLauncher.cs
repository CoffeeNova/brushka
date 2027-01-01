using Brushka.Windows.Contracts.Pairing;

namespace Brushka.Windows.Agent.Reset;

internal sealed class ResetLauncher : IResetLauncher
{
    private readonly IElevation _elevation;

    // Read and written only on the UI thread.
    private bool _isDialogOpen;

    public ResetLauncher(IElevation elevation)
    {
        _elevation = elevation;
    }

    // On the thread pool: the heartbeat needs the UI thread, and without it the service would end the agent.
    // The result is not shown: whoever declined knows it, and the tray item stays for another try.
    public async Task Start()
    {
        if (_isDialogOpen)
            return;

        _isDialogOpen = true;
        try
        {
            await Task.Run(() => _elevation.Start(ResetProtocol.ResetArgument));
        }
        finally
        {
            _isDialogOpen = false;
        }
    }
}
