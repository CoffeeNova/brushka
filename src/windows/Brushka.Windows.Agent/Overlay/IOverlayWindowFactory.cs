namespace Brushka.Windows.Agent.Overlay;

internal interface IOverlayWindowFactory
{
    IOverlayWindow CreateWithContent(MonitorArea monitor, Action deactivated);

    IOverlayWindow CreateBackground(MonitorArea monitor, Action deactivated);
}
