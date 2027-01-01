using Brushka.Windows.Contracts.Pairing;

namespace Brushka.Windows.Agent.UnitTests;

internal static class PairingCodes
{
    public static PairingCode Create(string userCode) =>
        new(userCode, $"https://panel.example/devices/add?code={userCode}");
}
