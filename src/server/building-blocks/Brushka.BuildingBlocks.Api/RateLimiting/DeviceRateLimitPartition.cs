using System.Threading.RateLimiting;
using Brushka.BuildingBlocks.Application.Callers;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Brushka.BuildingBlocks.Api.RateLimiting;

public static class DeviceRateLimitPartition
{
    /// <summary>A fixed window of its own for each calling device.</summary>
    public static RateLimitPartition<Guid> Of(HttpContext context, int permitLimit, TimeSpan window)
    {
        ArgumentNullException.ThrowIfNull(context);
        return RateLimitPartition.GetFixedWindowLimiter(
            context.RequestServices.GetRequiredService<ICallerContext>().RequiredDeviceId,
            _ => FixedWindow.Of(permitLimit, window)
        );
    }
}
