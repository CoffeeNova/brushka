using Brushka.Windows.Application.Agents;
using Brushka.Windows.Application.Bootstrap;
using Brushka.Windows.Application.Server;
using Brushka.Windows.Application.Sessions;
using Brushka.Windows.Infrastructure.Bootstrap;
using Brushka.Windows.Service.Hosting;
using Microsoft.Extensions.Logging.EventLog;
using Serilog;
using Serilog.Core;
using Serilog.Extensions.Logging;
using Serilog.Formatting.Compact;

namespace Brushka.Windows.Service.Bootstrap;

internal static class WindowsServiceBootstrap
{
    internal const string ServiceName = "Brushka";

    internal static readonly TimeSpan StopTimeout = TimeSpan.FromSeconds(10);

    // Longer than StopTimeout: STOPPED must not be reported before the host is disposed and its failure is logged.
    internal static readonly TimeSpan ConnectionStopTimeout = StopTimeout + TimeSpan.FromSeconds(5);

    extension(HostApplicationBuilder builder)
    {
        // Configuration sources: docs/architecture/overview.md, section 6.5.
        public HostApplicationBuilder UseServiceConfiguration(ServiceHostPaths paths, string[] filteredArgs)
        {
            var configuration = builder.Configuration;
            configuration.Sources.Clear();
            configuration.AddJsonFile(Path.Combine(paths.ContentRoot, "appsettings.json"), optional: false);
            configuration.AddJsonFile(
                Path.Combine(paths.ContentRoot, $"appsettings.{builder.Environment.EnvironmentName}.json"),
                optional: true
            );
            configuration.AddJsonFile(Path.Combine(paths.DataRoot, "appsettings.machine.json"), optional: true);
            configuration.AddCommandLine(filteredArgs);
            return builder;
        }

        public HostApplicationBuilder AddServiceHost(ServiceHostPaths paths, ServiceRunMode runMode)
        {
            builder.Services.Configure<HostOptions>(options => options.ShutdownTimeout = StopTimeout);
            if (runMode == ServiceRunMode.Service)
                builder.AddServiceLifetime();

            builder.Services.AddMediator(options => options.ServiceLifetime = ServiceLifetime.Scoped);
            var policy = builder.Environment.IsDevelopment()
                ? ServerAddressPolicy.AllowHttp
                : ServerAddressPolicy.HttpsOnly;
            // Before the configuration is bound, so a configured interval wins. There are no notifications in console mode.
            if (runMode == ServiceRunMode.Console)
                builder.AddConsoleRefreshInterval();

            builder
                .Services.AddWindowsApplication(builder.Configuration, policy)
                .AddWindowsInfrastructure(paths.DataRoot);
            builder.Services.AddSingleton(new AgentExecutable(paths.AgentExecutable));
            builder.AddHostedServices(runMode);
            builder.Services.Configure<ConsoleLifetimeOptions>(options => options.SuppressStatusMessages = true);
            builder.Services.AddHostedService(provider => new ServiceLifecycleLogger(
                provider.GetRequiredService<ILogger<ServiceLifecycleLogger>>(),
                runMode
            ));
            return builder;
        }

        // The last registration of IHostLifetime wins, so this comes after CreateBuilder.
        public HostApplicationBuilder UseServiceConnection(IServiceConnection connection)
        {
            builder.Services.AddSingleton(connection);
            builder.Services.AddSingleton<IHostLifetime, ServiceConnectionLifetime>();
            return builder;
        }

        // ClearProviders is never called: the Event Log provider that AddWindowsService adds must stay.
        // The Warning filter is what the default builder sets and DisableDefaults skips.
        public HostApplicationBuilder AddServiceLogging(ServiceHostPaths paths, ServiceRunMode runMode)
        {
            builder.Logging.AddFilter<EventLogLoggerProvider>(level => level >= LogLevel.Warning);
            builder.Logging.AddConfiguration(builder.Configuration.GetSection("Logging"));
            // Not AddSerilog: it also adds a rule that lets every level through, whatever the configuration says.
            builder.Services.AddSingleton<ILoggerProvider>(_ => new SerilogLoggerProvider(
                CreateFileLogger(paths),
                dispose: true
            ));
            if (runMode == ServiceRunMode.Console)
                builder.Logging.AddConsole();

            return builder;
        }

        // They start in this order, after the migration of the local database.
        private void AddHostedServices(ServiceRunMode runMode)
        {
            builder.Services.AddHostedService<SessionMonitor>();
            builder.Services.AddHostedService<UsageMonitor>();
            builder.Services.AddHostedService<PairingStartup>();
#if DEBUG
            if (runMode == ServiceRunMode.Console && builder.Environment.IsDevelopment())
                builder.AddDevelopmentModes();
#endif
            if (runMode == ServiceRunMode.Service)
                builder.Services.AddHostedService<AgentSupervision>();
            else
                builder.Services.AddHostedService<DevelopmentAgentChannel>();

            builder.Services.AddHostedService<ResetListening>();
            builder.Services.AddHostedService<ServerReachabilityCheck>();
        }

#if DEBUG
        private void AddDevelopmentModes()
        {
            builder.Services.AddHostedService<DevelopmentPairing>();
            if (builder.Configuration.GetValue<bool>(DevelopmentOverlay.SwitchKey))
                builder.Services.AddHostedService<DevelopmentOverlay>();
        }
#endif

        // Kept for the Event Log provider it adds under the service control manager. UseServiceConnection replaces its
        // lifetime.
        private void AddServiceLifetime() =>
            builder.Services.AddWindowsService(options => options.ServiceName = ServiceName);

        private void AddConsoleRefreshInterval() =>
            builder.Services.Configure<SessionOptions>(options => options.RefreshInterval = TimeSpan.FromSeconds(5));
    }

    // For failures before the host and its logging exist. The hosting package names its source after the assembly too.
    internal static ILoggerFactory CreateStartupLoggerFactory() =>
        LoggerFactory.Create(logging =>
            logging.AddEventLog(new EventLogSettings { SourceName = "Brushka.Windows.Service" })
        );

    // Filtering stays with Microsoft.Extensions.Logging. No enrichers: they would add machine or user names.
    private static Logger CreateFileLogger(ServiceHostPaths paths) =>
        new LoggerConfiguration()
            .MinimumLevel.Verbose()
            .WriteTo.File(
                new CompactJsonFormatter(),
                Path.Combine(paths.DataRoot, "logs", "service-.log"),
                rollingInterval: RollingInterval.Day,
                fileSizeLimitBytes: 10 * 1024 * 1024,
                rollOnFileSizeLimit: true,
                retainedFileCountLimit: 14
            )
            .CreateLogger();
}
