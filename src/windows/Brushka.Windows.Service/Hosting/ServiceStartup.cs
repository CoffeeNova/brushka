using Brushka.Windows.Application.Bootstrap;
using Brushka.Windows.Application.Security;
using Brushka.Windows.Application.Storage;
using Brushka.Windows.Service.Bootstrap;

namespace Brushka.Windows.Service.Hosting;

// ADR-0030, decision 3.
internal static class ServiceStartup
{
    public static SingleInstanceHost CreateHost(
        string[] args,
        ServiceHostPaths paths,
        RedirectionGuardResult redirectionGuard,
        IFileSystem files,
        IServiceConnection? connection = null
    )
    {
        var dataRoot = DataRootProtections.Create(files).Ensure(paths.DataRoot);
        if (dataRoot is DataRootRejectedError rejected)
        {
            throw new InvalidOperationException(
                $"Data root rejected ({rejected.Defect.Describe()}): {paths.DataRoot}."
            );
        }

        var instanceLock = SingleInstanceLock.Acquire(files, paths.DataRoot);
        var builder = ServiceHostFactory.CreateBuilder(args, paths);
        if (connection is not null)
            builder.UseServiceConnection(connection);

        var host = builder.Build();
        var logger = host.Services.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(ServiceStartup));
        StartupReport.Write(logger, new StartupFacts(redirectionGuard, dataRoot));
        return new SingleInstanceHost(host, instanceLock);
    }
}
