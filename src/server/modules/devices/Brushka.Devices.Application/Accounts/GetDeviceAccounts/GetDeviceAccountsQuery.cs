using Brushka.BuildingBlocks.Contracts.Errors;
using Brushka.Devices.Application.Accounts.Models;
using Mediator;

namespace Brushka.Devices.Application.Accounts.GetDeviceAccounts;

public sealed record GetDeviceAccountsQuery(Guid DeviceId) : IQuery<GetDeviceAccountsResult>;

public sealed record DeviceAccountsModel(IReadOnlyList<DeviceAccountModel> Accounts);

public union GetDeviceAccountsResult(DeviceAccountsModel, NotFoundError);
