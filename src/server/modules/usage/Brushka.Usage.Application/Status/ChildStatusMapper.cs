using Brushka.Devices.Contracts.Accounts;
using Brushka.Policies.Contracts.Limits;
using Brushka.Usage.Application.Status.Models;
using Brushka.Usage.Domain.Days;
using Riok.Mapperly.Abstractions;

namespace Brushka.Usage.Application.Status;

[Mapper]
internal static partial class ChildStatusMapper
{
    public static partial CountedAccount ToCounted(ChildAccount account);

    public static partial DeviceUsedSeconds ToUsed(DeviceSeconds device);

    public static partial DeviceStatusModel ToModel(DeviceTimeLeft device, long usedSeconds);
}
