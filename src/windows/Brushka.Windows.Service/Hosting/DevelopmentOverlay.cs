#if DEBUG
using Brushka.Windows.Application.Overlay;

namespace Brushka.Windows.Service.Hosting;

// Shows and hides the overlay without a limit. Debug builds only: it must not be in the installed program.
internal sealed class DevelopmentOverlay : BackgroundService
{
    public const string SwitchKey = "Development:Overlay";

    private static readonly TimeSpan _hiddenTime = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan _shownTime = TimeSpan.FromSeconds(30);

    private readonly ISessionOverlay _overlay;
    private readonly TimeProvider _time;

    public DevelopmentOverlay(IOverlayOrders overlays, TimeProvider time)
    {
        _overlay = overlays.ForDevelopment();
        _time = time;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                await Task.Delay(_hiddenTime, _time, stoppingToken);
                _overlay.Show();
                await Task.Delay(_shownTime, _time, stoppingToken);
                _overlay.Hide();
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Nothing is lost: the end of the connection hides the overlay.
        }
    }
}
#endif
