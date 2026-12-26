using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;

namespace Brushka.Windows.Agent.About;

internal sealed class AvaloniaBrowser : IBrowser
{
    // The link is in a window, so one is open when this is called.
    public async Task Open(Uri address)
    {
        if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime { Windows: [var window, ..] })
            await window.Launcher.LaunchUriAsync(address);
    }
}
