using Brushka.BuildingBlocks.Contracts.Errors;
using Brushka.Usage.Application.Sync.Models;
using Brushka.Usage.Domain.Intervals;
using Mediator;

namespace Brushka.Usage.Application.Sync.SyncDevice;

public sealed record SyncDeviceCommand(IReadOnlyList<ReportedInterval> Intervals) : ICommand<SyncDeviceResult>
{
    public override string ToString() => nameof(SyncDeviceCommand);
}

public union SyncDeviceResult(SyncDeviceModel, NotFoundError);
