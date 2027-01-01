using Brushka.BuildingBlocks.Application.Bootstrap;
using Brushka.Devices.Application.Accounts;
using Brushka.Devices.Application.Accounts.UnmapRemovedChild;
using Brushka.Devices.Application.Devices;
using Brushka.Devices.Application.Pairing.CompensatePairings;
using Brushka.Devices.Contracts.Accounts;
using Brushka.Devices.Contracts.Devices;
using Brushka.Devices.Domain.Accounts;
using Brushka.Families.Contracts.Children;
using Microsoft.Extensions.DependencyInjection;

namespace Brushka.Devices.Application.Bootstrap;

public static class DevicesApplicationBootstrap
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddDevicesApplication() =>
            services
                .AddScoped<IPairingCompensation, PairingCompensation>()
                .AddScoped<IChildDevices, ChildDevices>()
                .AddScoped<IMappedAccounts, MappedAccounts>()
                .AddScoped<IDeviceSyncTimes, DeviceSyncTimes>()
                .AddIntegrationEvent<AccountUnmappedDomainEvent, ChildAccountUnmapped>(
                    "devices.child-account-unmapped",
                    unmapped => new ChildAccountUnmapped(unmapped.FamilyId, unmapped.DeviceId, unmapped.ChildId)
                )
                .AddIntegrationEventHandler<ChildProfileRemoved, UnmapRemovedChildHandler>();
    }
}
