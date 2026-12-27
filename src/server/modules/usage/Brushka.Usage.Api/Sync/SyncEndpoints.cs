using System.Diagnostics;
using Brushka.BuildingBlocks.Api;
using Brushka.BuildingBlocks.Contracts.Errors;
using Brushka.Shared.Contracts.Sync;
using Brushka.Usage.Api.RateLimiting;
using Brushka.Usage.Application;
using Brushka.Usage.Application.Sync.Models;
using Brushka.Usage.Application.Sync.SyncDevice;
using Brushka.Usage.Domain.Intervals;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

namespace Brushka.Usage.Api.Sync;

internal static class SyncEndpoints
{
    // Fits the largest number of intervals with the SIDs of Windows user accounts (about 200 bytes each).
    private const int BodyLimit = 131072;

    extension(RouteGroupBuilder group)
    {
        public RouteGroupBuilder MapSyncEndpoints()
        {
            group
                .MapPost("/devices/me/sync", Sync)
                .RequireAuthorization(UsageAccessPolicies.DeviceToken)
                .WithTags("Devices")
                .WithMetadata(new RequestSizeLimitAttribute(BodyLimit))
                .RequireRateLimiting(UsageRateLimits.DeviceSync)
                .Produces(StatusCodes.Status401Unauthorized)
                .Produces(StatusCodes.Status413PayloadTooLarge)
                .Produces(StatusCodes.Status429TooManyRequests);
            return group;
        }
    }

    private static async Task<Results<Ok<SyncResponse>, ValidationProblem, NotFound>> Sync(
        SyncRequest request,
        IMediator mediator,
        CancellationToken cancellationToken
    )
    {
        // The JSON reader accepts a null item, and built-in validation skips it.
        // ReSharper disable once ConditionIsAlwaysTrueOrFalseAccordingToNullableAPIContract : a JSON array can hold null
        if (request.Intervals.Any(interval => interval is null))
            return ValidationProblems.Of("intervals", "An interval must not be null.");

        var command = new SyncDeviceCommand([.. request.Intervals.Select(ToReported)]);
        var result = await mediator.Send(command, cancellationToken);
        return result switch
        {
            SyncDeviceModel model => TypedResults.Ok(SyncResponseMapper.ToResponse(model)),
            NotFoundError => TypedResults.NotFound(),
            null => throw new UnreachableException(),
        };
    }

    private static ReportedInterval ToReported(SyncInterval interval) =>
        new(interval.Id, interval.Sid, interval.StartedAt, interval.DurationMilliseconds);
}
