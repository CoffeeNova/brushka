using Brushka.Devices.Contracts.Accounts;
using Brushka.Policies.Contracts.Limits;
using Brushka.Usage.Application.Sync.Models;
using Brushka.Usage.Domain.Intervals;
using Riok.Mapperly.Abstractions;

namespace Brushka.Usage.Application.Sync;

[Mapper]
internal static partial class SyncDeviceMapper
{
    public static partial UsageAccount ToAccount(MappedAccount account);

    public static partial ChildLimitsModel ToModel(ChildLimits limits);
}
