using Brushka.Identity.Contracts.Devices;
using Brushka.Identity.Contracts.Parents;

namespace Brushka.Usage.Application;

public static class UsageAccessPolicies
{
    public const string DeviceToken = DevicePolicies.DeviceToken;
    public const string ParentAccount = ParentPolicies.ParentAccount;
}
