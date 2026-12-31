using Brushka.BuildingBlocks.Application.Callers;
using Brushka.BuildingBlocks.Application.Data;
using Brushka.BuildingBlocks.Contracts.Errors;
using Brushka.Devices.Application.Devices.Models;
using Brushka.Devices.Domain.Devices;
using Mediator;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Brushka.Devices.Application.Devices.ReportClient;

public sealed class ReportClientHandler : ICommandHandler<ReportClientCommand, ReportClientResult>
{
    private readonly IRepository<Device> _devices;
    private readonly ICallerContext _caller;
    private readonly IClientVersionWrites _versionWrites;
    private readonly IModuleCommits _commits;
    private readonly ILogger<ReportClientHandler> _logger;

    public ReportClientHandler(
        IRepository<Device> devices,
        ICallerContext caller,
        IClientVersionWrites versionWrites,
        [FromKeyedServices(DevicesModule.Key)] IModuleCommits commits,
        ILogger<ReportClientHandler> logger
    )
    {
        _devices = devices;
        _caller = caller;
        _versionWrites = versionWrites;
        _commits = commits;
        _logger = logger;
    }

    public async ValueTask<ReportClientResult> Handle(ReportClientCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var result = await CommitAttempts.Run(token => TryReport(command, token), cancellationToken);
        if (result is DeviceModel device)
            _logger.LogInformation("Updated client versions for device {DeviceId}.", device.Id);
        return result;
    }

    private async Task<AttemptResult<ReportClientResult>> TryReport(
        ReportClientCommand command,
        CancellationToken cancellationToken
    )
    {
        var device = await _devices.GetById(_caller.RequiredDeviceId, cancellationToken);
        if (device is null)
            return Finished(new NotFoundError());
        if (device.ReportClient(command.OsVersion, command.ClientVersion) is ValidationError invalid)
            return Finished(invalid);

        _versionWrites.MarkPairWritten(device);
        var commit = await _commits.Commit(cancellationToken);
        if (commit is ConflictError conflict)
            return conflict;

        return Finished(DeviceMapper.ToModel(device));
    }

    private static AttemptFinished<ReportClientResult> Finished(ReportClientResult result) => new(result);
}
