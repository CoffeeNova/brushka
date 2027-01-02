namespace Brushka.Windows.Agent.Overlay;

internal sealed record ForegroundTaken;

internal sealed record ForegroundRefusedError;

internal union TakeForegroundResult(ForegroundTaken, ForegroundRefusedError);
