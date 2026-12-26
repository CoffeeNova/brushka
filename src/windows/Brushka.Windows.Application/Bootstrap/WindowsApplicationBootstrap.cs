using Brushka.Windows.Application.Accounting;
using Brushka.Windows.Application.Agents;
using Brushka.Windows.Application.Credentials;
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
            services.AddSingleton<IValidateOptions<ServerOptions>>(new ServerOptionsValidator(policy));
            services
                .AddOptions<ServerOptions>()
                .Bind(configuration.GetSection(ServerOptions.SectionName))
                .ValidateOnStart();
            services.AddSingleton<IValidateOptions<SessionOptions>, SessionOptionsValidator>();
            services
                .AddOptions<SessionOptions>()
                .Bind(configuration.GetSection(SessionOptions.SectionName))
                .ValidateOnStart();
            services.AddSingleton<ISessionReader, SessionReader>();
            services.AddSingleton<ISessionTracker, SessionTracker>();
            services.AddSingleton<IServiceClock, ServiceClock>();
            services.AddSingleton<IUsageMeter, UsageMeter>();
            services.AddSingleton<IRestartBackoff, RestartBackoff>();
            services.AddSingleton<IAgentChannelFactory, AgentChannelFactory>();
            services.AddSingleton<ISessionAgentFactory, SessionAgentFactory>();
            services.AddSingleton<ILeftoverAgents, LeftoverAgents>();
            services.AddSingleton<IAgentSupervisor, AgentSupervisor>();
            services.AddSingleton<ICredentialProtection, CredentialProtection>();
            services.AddScoped<ITimeKeeping, TimeKeeping>();
            services.AddScoped<IUsageRecorder, UsageRecorder>();
            services.AddScoped<IUsageToday, UsageToday>();
            services.AddScoped<IDeviceCredentials, DeviceCredentials>();
            return services;
        }
    }
}
