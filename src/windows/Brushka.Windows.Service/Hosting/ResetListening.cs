using Brushka.Windows.Application.Pairing;

namespace Brushka.Windows.Service.Hosting;

internal sealed class ResetListening : BackgroundService
{
    private readonly IResetListener _listener;

    public ResetListening(IResetListener listener)
    {
        _listener = listener;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await _listener.Run(stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Nothing is lost: the service stops.
        }
    }
}
