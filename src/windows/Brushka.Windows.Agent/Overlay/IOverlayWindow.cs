namespace Brushka.Windows.Agent.Overlay;

internal interface IOverlayWindow
{
    bool IsActive { get; }

    void Show();

    // Makes the window topmost again, then activates it.
    void BringToFront();

    // The only close that the agent asks for.
    void Release();
}
