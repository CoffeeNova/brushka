using Brushka.BuildingBlocks.Api;
using Brushka.Devices.Application;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace Brushka.Devices.Api;

internal static class ParentRouteExtensions
{
    extension(RouteHandlerBuilder route)
    {
        public RouteHandlerBuilder RequireParentAccount() =>
            route
                .RequireAuthorization(DeviceAccessPolicies.ParentAccount)
                .WithTags(DevicesApiTags.Devices)
                .ProducesAuthErrors()
                .Produces(StatusCodes.Status404NotFound);
    }
}
