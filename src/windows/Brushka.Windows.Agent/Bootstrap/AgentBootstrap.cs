using System.Reflection;
using Brushka.Windows.Agent.About;
using Brushka.Windows.Agent.Browsing;
using Brushka.Windows.Agent.Connection;
using Brushka.Windows.Agent.Hosting;
using Brushka.Windows.Agent.Overlay;
using Brushka.Windows.Agent.Pairing;
using Brushka.Windows.Agent.Reset;
using Brushka.Windows.Agent.State;
using Brushka.Windows.Agent.Threading;
using Brushka.Windows.Agent.Tray;
using Brushka.Windows.Agent.Windowing;
using Microsoft.Extensions.DependencyInjection;

namespace Brushka.Windows.Agent.Bootstrap;

internal static class AgentBootstrap
{
    private const string RepositoryUrlKey = "RepositoryUrl";

    extension(IServiceCollection services)
    {
        public IServiceCollection AddAgent(Action<int> shutdown)
        {
            services.AddConnection(shutdown);
            services.AddSingleton<IBrowser, AvaloniaBrowser>();
            services.AddSingleton(typeof(ISingleWindow<>), typeof(SingleWindow<>));
            services.AddAbout();
            services.AddPairing();
            services.AddOverlay();
            services.AddSingleton<IElevation, WindowsElevation>();
            services.AddSingleton<IResetLauncher, ResetLauncher>();
            services.AddSingleton<ITrayViewModel, TrayViewModel>();
            services.AddSingleton<ITrayPresenter, TrayPresenter>();
            return services;
        }

        // The elevated process: no tray icon and no connection of an agent.
        public IServiceCollection AddReset()
        {
            services.AddSingleton(TimeProvider.System);
            services.AddSingleton<IPipeConnector, PipeConnector>();
            services.AddSingleton<IResetClient, ResetClient>();
            services.AddSingleton<IResetViewModel, ResetViewModel>();
            services.AddSingleton<IResetWindowFactory, ResetWindowFactory>();
            return services;
        }

        private void AddConnection(Action<int> shutdown)
        {
            services.AddSingleton(TimeProvider.System);
            services.AddSingleton<IUiDispatcher, AvaloniaUiDispatcher>();
            services.AddSingleton<IAgentState, AgentState>();
            services.AddSingleton<IPipeConnector, PipeConnector>();
            services.AddSingleton<IServiceLink, ServiceLink>();
            services.AddSingleton<IAgentLifetime>(provider => new AgentLifetime(
                provider.GetRequiredService<IServiceLink>(),
                shutdown
            ));
        }

        private void AddAbout()
        {
            services.AddSingleton(Build(typeof(AgentBootstrap).Assembly));
            services.AddSingleton<IAboutWindowFactory, AboutWindowFactory>();
            services.AddSingleton<IAboutPresenter, AboutPresenter>();
        }

        private void AddPairing()
        {
            services.AddSingleton<IShownCode, ShownCode>();
            services.AddSingleton<IPairingWindowFactory, PairingWindowFactory>();
            services.AddSingleton<IPairingPresenter, PairingPresenter>();
        }

        private void AddOverlay()
        {
            services.AddSingleton<ISessionLock, WindowsSessionLock>();
            services.AddSingleton<IForeground, WindowsForeground>();
            services.AddSingleton<IMonitors, AvaloniaMonitors>();
            services.AddSingleton<IOverlayWindowFactory, OverlayWindowFactory>();
            services.AddSingleton<IOverlayPresenter, OverlayPresenter>();
        }
    }

    private static BuildInfo Build(Assembly assembly) =>
        BuildInfo.Parse(
            assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion,
            assembly
                .GetCustomAttributes<AssemblyMetadataAttribute>()
                .Single(attribute => attribute.Key == RepositoryUrlKey)
                .Value!
        );
}
