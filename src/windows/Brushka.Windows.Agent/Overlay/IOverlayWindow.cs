namespace Brushka.Windows.Agent.Overlay;

internal interface IOverlayWindow
{
    nint Handle { get; }

    void Show();

    // Covers the monitor again, above other topmost windows. Does not take the foreground.
    void BringToFront();

    // Only for the window with the content.
    void RestartIgnoredTime();

    // The only close that the agent asks for.
    void Release();
}
