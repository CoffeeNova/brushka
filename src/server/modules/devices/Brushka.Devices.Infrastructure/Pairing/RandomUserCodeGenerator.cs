using System.Security.Cryptography;
using Brushka.Devices.Application.Pairing;
using Brushka.Devices.Domain.Pairing;

namespace Brushka.Devices.Infrastructure.Pairing;

internal sealed class RandomUserCodeGenerator : IUserCodeGenerator
{
    public UserCode Generate() => UserCode.From(RandomNumberGenerator.GetString(UserCode.Alphabet, UserCode.Length));
}
