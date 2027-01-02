namespace Brushka.Windows.Agent.Connection;

internal enum LinkEnd
{
    Stopped,
    NeverWelcomed,
}

internal interface IServiceLink
{
    // Connects again and again. Ends only when cancelled, or when no welcome arrived in time after the call.
    Task<LinkEnd> Run(string pipeName, CancellationToken cancellationToken);

    // Both requests do nothing without a connection; nothing is kept for the next one.
    void StartPairing();

    void ConfirmOverlay();
}
