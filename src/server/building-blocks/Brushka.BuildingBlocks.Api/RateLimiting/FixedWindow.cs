using System.Threading.RateLimiting;

namespace Brushka.BuildingBlocks.Api.RateLimiting;

public static class FixedWindow
{
    public static FixedWindowRateLimiterOptions Of(int permitLimit, TimeSpan window) =>
        new()
        {
            PermitLimit = permitLimit,
            Window = window,
            QueueLimit = 0,
        };
}
