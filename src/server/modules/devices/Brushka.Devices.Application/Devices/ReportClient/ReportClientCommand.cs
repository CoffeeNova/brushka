using Brushka.BuildingBlocks.Contracts.Errors;
using Brushka.Devices.Application.Devices.Models;
using Mediator;

namespace Brushka.Devices.Application.Devices.ReportClient;

public sealed record ReportClientCommand(string OsVersion, string ClientVersion) : ICommand<ReportClientResult>;

public union ReportClientResult(DeviceModel, ValidationError, NotFoundError);
