using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;

namespace Brushka.Windows.Agent.Browsing;

internal sealed class AvaloniaBrowser : IBrowser
{
    // The link is in a window, so one is open when this is called.
    public async Task Open(Uri address)
    {
        var lifetime = Application.Current?.ApplicationLifetime;
        if (lifetime is IClassicDesktopStyleApplicationLifetime { Windows: [var window, ..] })
            await window.Launcher.LaunchUriAsync(address);
    }
}
