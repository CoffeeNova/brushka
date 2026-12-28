using Brushka.Web.Panel.Bootstrap;
using Brushka.Web.Panel.Session;
using Bunit;
using Bunit.TestDoubles;
using Microsoft.Extensions.DependencyInjection;

namespace Brushka.Web.Panel.UnitTests;

internal sealed class PanelContext : BunitContext
{
    public PanelContext()
    {
        Services.AddPanel("https://panel.test/");
        Services.AddSingleton(Starter);
        Services.AddSingleton(SignInPages);
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    public ISessionStarter Starter { get; } = Substitute.For<ISessionStarter>();

    public ISignInPages SignInPages { get; } = Substitute.For<ISignInPages>();

    public ISessionState Session => Services.GetRequiredService<ISessionState>();

    public ISessionStatusWriter SessionWriter => Services.GetRequiredService<ISessionStatusWriter>();

    public BunitNavigationManager Navigation => Services.GetRequiredService<BunitNavigationManager>();

    public IRenderedComponent<App> Open(string address, SessionStatus status)
    {
        Navigation.NavigateTo(address);
        SessionWriter.Set(status);
        return Render<App>();
    }
}
