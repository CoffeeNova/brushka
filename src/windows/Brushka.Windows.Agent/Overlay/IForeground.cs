namespace Brushka.Windows.Agent.Overlay;

internal interface IForeground
{
    bool IsForeground(nint window);

    TakeForegroundResult Take(nint window);
}
