using Brushka.Windows.Application.Broadcasting;
using Microsoft.Extensions.DependencyInjection;

namespace Brushka.Windows.Application.Overlay;

internal sealed class SessionOverlayFactory : ISessionOverlayFactory
{
    private readonly IServiceProvider _services;

    public SessionOverlayFactory(IServiceProvider services)
    {
        _services = services;
    }

    // The broadcaster is transient, so every overlay gets its own.
    public ISessionOverlay Create() =>
        new SessionOverlay(_services.GetRequiredService<ILatestValueBroadcaster<OverlayOrder>>());
}
