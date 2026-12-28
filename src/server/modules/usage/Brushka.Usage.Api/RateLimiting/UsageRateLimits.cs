using Brushka.BuildingBlocks.Api.RateLimiting;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

namespace Brushka.Usage.Api.RateLimiting;

internal static class UsageRateLimits
{
    public const string DeviceSync = "DeviceSync";
    private const int DeviceSyncPermitLimit = 12;

    extension(IServiceCollection services)
    {
        public IServiceCollection AddUsageRateLimits() =>
            services.AddRateLimiter(options =>
                options.AddPolicy(DeviceSync, context =>
                    DeviceRateLimitPartition.Of(context, DeviceSyncPermitLimit, TimeSpan.FromMinutes(1))
                )
            );
    }
}
