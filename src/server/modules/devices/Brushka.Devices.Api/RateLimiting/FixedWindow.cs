using System.Threading.RateLimiting;

namespace Brushka.Devices.Api.RateLimiting;

internal static class FixedWindow
{
    public static FixedWindowRateLimiterOptions Of(int permitLimit, TimeSpan window) =>
        new()
        {
            PermitLimit = permitLimit,
            Window = window,
            QueueLimit = 0,
        };
}
