using Brushka.BuildingBlocks.Application.Callers;
using Brushka.BuildingBlocks.Application.Data;
using Brushka.Devices.Application;
using Brushka.Devices.Domain.Devices;
using Brushka.Host.IntegrationTests.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace Brushka.Host.IntegrationTests.Devices;

internal static class RegisteredDevices
{
    public const string Name = "Laptop";
    public const string OsVersion = "Windows 11";
    public const string ClientVersion = "1.2.3";

    public static async Task<(Guid DeviceId, Guid FamilyId, string Token)> Register(TokenTestHost host, Guid familyId)
    {
        var device = await CreateAndSave(host.Factory.Services, familyId);
        var identity = await host.CreateDevice(familyId, device.Id);
        return (device.Id, familyId, identity.Token);
    }

    public static async Task<Device> CreateAndSave(IServiceProvider services, Guid familyId)
    {
        var device = Create(familyId);
        await Save(services, device);
        return device;
    }

    public static async Task<Device> Load(AsyncServiceScope scope, Guid deviceId)
    {
        var devices = scope.ServiceProvider.GetRequiredService<IRepository<Device>>();
        var device = await devices.GetById(deviceId, TestContext.CurrentContext.CancellationToken);
        return device.ShouldNotBeNull();
    }

    public static Device Create(Guid familyId) =>
        Device
            .Create(Guid.CreateVersion7(), familyId, Name, DevicePlatform.Windows, OsVersion, ClientVersion)
            .Value.ShouldBeOfType<Device>();

    public static async Task Save(IServiceProvider services, Device device)
    {
        await using var scope = services.CreateAsyncScope();
        scope
            .ServiceProvider.GetRequiredService<ICallerContextWriter>()
            .Initialize(new ParentCaller(Guid.NewGuid()), [device.FamilyId]);
        scope.ServiceProvider.GetRequiredService<IRepository<Device>>().Add(device);
        await scope
            .ServiceProvider.GetRequiredKeyedService<IUnitOfWork>(DevicesModule.Key)
            .SaveChanges(TestContext.CurrentContext.CancellationToken);
    }
}
