using Brushka.Devices.Domain.Pairing;

namespace Brushka.Devices.Application.Pairing;

public interface IUserCodeGenerator
{
    UserCode Generate();
}
