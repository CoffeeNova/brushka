using Brushka.Windows.Application.Accounting;
using Brushka.Windows.Application.Agents;
using Brushka.Windows.Application.Broadcasting;
using Brushka.Windows.Application.Credentials;
using Brushka.Windows.Application.Overlay;
using Brushka.Windows.Application.Pairing;
using Brushka.Windows.Application.Server;
using Brushka.Windows.Application.Sessions;
using Brushka.Windows.Application.Time;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Brushka.Windows.Application.Bootstrap;

public static class WindowsApplicationBootstrap
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddWindowsApplication(IConfiguration configuration, ServerAddressPolicy policy)
        {
            services.AddTransient(typeof(ILatestValueBroadcaster<>), typeof(LatestValueBroadcaster<>));
            services.AddServer(configuration, policy);
            services.AddSessions(configuration);
            services.AddAccounting();
            services.AddAgents();
            services.AddOverlay();
            services.AddPairing(configuration, policy);
            return services;
        }

        private void AddServer(IConfiguration configuration, ServerAddressPolicy policy)
        {
            services.AddSingleton<IValidateOptions<ServerOptions>>(new ServerOptionsValidator(policy));
            services
                .AddOptions<ServerOptions>()
                .Bind(configuration.GetSection(ServerOptions.SectionName))
                .ValidateOnStart();
        }

        private void AddSessions(IConfiguration configuration)
        {
            services.AddSingleton<IValidateOptions<SessionOptions>, SessionOptionsValidator>();
            services
                .AddOptions<SessionOptions>()
                .Bind(configuration.GetSection(SessionOptions.SectionName))
                .ValidateOnStart();
            services.AddSingleton<ISessionReader, SessionReader>();
            services.AddSingleton<ISessionTracker, SessionTracker>();
        }

        private void AddAccounting()
        {
            services.AddSingleton<IServiceClock, ServiceClock>();
            services.AddSingleton<IUsageMeter, UsageMeter>();
            services.AddSingleton<IAccountingGate, AccountingGate>();
            services.AddScoped<ITimeKeeping, TimeKeeping>();
            services.AddScoped<IUsageRecorder, UsageRecorder>();
            services.AddScoped<IUsageToday, UsageToday>();
        }

        private void AddAgents()
        {
            services.AddSingleton<IRestartBackoff, RestartBackoff>();
            services.AddSingleton<IAgentChannelFactory, AgentChannelFactory>();
            services.AddSingleton<ISessionAgentFactory, SessionAgentFactory>();
            services.AddSingleton<ILeftoverAgents, LeftoverAgents>();
            services.AddSingleton<IAgentSupervisor, AgentSupervisor>();
        }

        private void AddOverlay()
        {
            services.AddSingleton<ISessionOverlayFactory, SessionOverlayFactory>();
            services.AddSingleton<IOverlayOrders, OverlayOrders>();
        }

        private void AddPairing(IConfiguration configuration, ServerAddressPolicy policy)
        {
            services.AddSingleton<IValidateOptions<PairingOptions>>(new PairingOptionsValidator(policy));
            services
                .AddOptions<PairingOptions>()
                .Bind(configuration.GetSection(PairingOptions.SectionName))
                .ValidateOnStart();
            services.AddSingleton<IConfirmationLinks, ConfirmationLinks>();
            services.AddSingleton<IPairingState, PairingState>();
            services.AddSingleton<IPairingReset, PairingReset>();
            services.AddSingleton<IResetListener, ResetListener>();
            services.AddScoped<IFamilyDataRemoval, FamilyDataRemoval>();
            services.AddSingleton<ICredentialProtection, CredentialProtection>();
            services.AddScoped<IDeviceCredentials, DeviceCredentials>();
        }
    }
}
