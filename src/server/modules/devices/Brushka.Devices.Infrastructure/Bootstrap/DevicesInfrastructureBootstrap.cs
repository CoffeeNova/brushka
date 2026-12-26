using Brushka.BuildingBlocks.Infrastructure.Bootstrap;
using Brushka.BuildingBlocks.Infrastructure.Jobs;
using Brushka.Devices.Application;
using Brushka.Devices.Application.Accounts;
using Brushka.Devices.Application.Devices.ReportClient;
using Brushka.Devices.Application.Pairing;
using Brushka.Devices.Domain.Accounts;
using Brushka.Devices.Domain.Devices;
using Brushka.Devices.Domain.Pairing;
using Brushka.Devices.Infrastructure.Accounts;
using Brushka.Devices.Infrastructure.Data;
using Brushka.Devices.Infrastructure.Devices.ReportClient;
using Brushka.Devices.Infrastructure.Pairing;
using Microsoft.Extensions.DependencyInjection;

namespace Brushka.Devices.Infrastructure.Bootstrap;

public static class DevicesInfrastructureBootstrap
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddDevicesInfrastructure()
        {
            services.AddModuleDbContext<DevicesDbContext>(DevicesDbContext.Schema, DevicesModule.Key);
            services.AddRepositories<Device, DevicesDbContext>();
            services.AddScoped<IClientVersionWrites, ClientVersionWrites>();
            services.AddRepositories<DeviceAccount, DevicesDbContext>();
            services.AddScoped<IDeviceAccountsLock, AdvisoryDeviceAccountsLock>();
            services.AddRepositories<PairingRequest, DevicesDbContext>();
            services.AddSingleton<IUserCodeGenerator, RandomUserCodeGenerator>();
            services.AddModuleCommits<DevicesDbContext>(DevicesModule.Key);
            services.AddScoped<ICleanupJob, ExpiredPairingsCleanupJob>();
            services.AddScoped<ICleanupJob, RemovedAccountsCleanupJob>();
            return services;
        }
    }
}
