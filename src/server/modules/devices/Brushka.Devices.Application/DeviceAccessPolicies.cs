using Brushka.Identity.Contracts.Devices;
using Brushka.Identity.Contracts.Parents;

namespace Brushka.Devices.Application;

public static class DeviceAccessPolicies
{
    public const string DeviceToken = DevicePolicies.DeviceToken;

    public const string VerifiedParent = ParentPolicies.VerifiedParent;

    public const string ParentAccount = ParentPolicies.ParentAccount;
}
