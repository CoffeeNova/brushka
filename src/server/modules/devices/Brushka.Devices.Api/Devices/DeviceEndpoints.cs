using System.Diagnostics;
using Brushka.BuildingBlocks.Api;
using Brushka.BuildingBlocks.Contracts.Errors;
using Brushka.Devices.Api.RateLimiting;
using Brushka.Devices.Application;
using Brushka.Devices.Application.Devices.GetCurrentDevice;
using Brushka.Devices.Application.Devices.GetDevice;
using Brushka.Devices.Application.Devices.ListFamilyDevices;
using Brushka.Devices.Application.Devices.Models;
using Brushka.Devices.Application.Devices.ReportClient;
using Brushka.Shared.Contracts.Devices;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;

namespace Brushka.Devices.Api.Devices;

internal static class DeviceEndpoints
{
    extension(RouteGroupBuilder group)
    {
        public RouteGroupBuilder MapDeviceEndpoints()
        {
            var devices = group
                .MapGroup("/devices/me")
                .RequireAuthorization(DeviceAccessPolicies.DeviceToken)
                .WithTags(DevicesApiTags.Devices);
            devices.MapGet("", Get).Produces(StatusCodes.Status401Unauthorized);
            devices
                .MapPut("/client", Report)
                .RequireRateLimiting(DeviceRateLimits.DeviceReport)
                .Produces(StatusCodes.Status401Unauthorized)
                .Produces(StatusCodes.Status429TooManyRequests);
            group.MapGet("/families/{familyId:guid}/devices", List).RequireParentAccount();
            group.MapGet("/devices/{deviceId:guid}", GetOne).RequireParentAccount();
            return group;
        }
    }

    private static async Task<Results<Ok<DeviceResponse[]>, NotFound>> List(
        Guid familyId,
        IMediator mediator,
        CancellationToken cancellationToken
    )
    {
        var result = await mediator.Send(new ListFamilyDevicesQuery(familyId), cancellationToken);
        return result switch
        {
            FamilyDevicesModel model => TypedResults.Ok<DeviceResponse[]>([
                .. model.Devices.Select(DeviceResponseMapper.ToResponse),
            ]),
            NotFoundError => TypedResults.NotFound(),
            null => throw new UnreachableException(),
        };
    }

    private static async Task<Results<Ok<DeviceResponse>, NotFound>> GetOne(
        Guid deviceId,
        IMediator mediator,
        CancellationToken cancellationToken
    )
    {
        var result = await mediator.Send(new GetDeviceQuery(deviceId), cancellationToken);
        return result switch
        {
            DeviceModel device => TypedResults.Ok(DeviceResponseMapper.ToResponse(device)),
            NotFoundError => TypedResults.NotFound(),
            null => throw new UnreachableException(),
        };
    }

    private static async Task<Results<Ok<CurrentDeviceResponse>, NotFound>> Get(
        IMediator mediator,
        CancellationToken cancellationToken
    )
    {
        var result = await mediator.Send(new GetCurrentDeviceQuery(), cancellationToken);
        return result switch
        {
            CurrentDeviceModel device => TypedResults.Ok(DeviceResponseMapper.ToResponse(device)),
            NotFoundError => TypedResults.NotFound(),
            null => throw new UnreachableException(),
        };
    }

    private static async Task<Results<NoContent, ValidationProblem, NotFound>> Report(
        ReportClientRequest request,
        IMediator mediator,
        CancellationToken cancellationToken
    )
    {
        var result = await mediator.Send(
            new ReportClientCommand(request.OsVersion, request.ClientVersion),
            cancellationToken
        );
        return result switch
        {
            DeviceModel => TypedResults.NoContent(),
            ValidationError error => ValidationProblems.From(error),
            NotFoundError => TypedResults.NotFound(),
            null => throw new UnreachableException(),
        };
    }
}
