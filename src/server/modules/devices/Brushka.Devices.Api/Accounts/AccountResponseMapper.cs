using Brushka.Devices.Application.Accounts.Models;
using Brushka.Shared.Contracts.Devices;
using Riok.Mapperly.Abstractions;

namespace Brushka.Devices.Api.Accounts;

[Mapper]
internal static partial class AccountResponseMapper
{
    public static partial DeviceAccountResponse ToResponse(DeviceAccountModel model);
}
