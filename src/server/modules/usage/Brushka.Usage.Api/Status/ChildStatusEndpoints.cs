using System.Diagnostics;
using Brushka.BuildingBlocks.Api;
using Brushka.BuildingBlocks.Contracts.Errors;
using Brushka.Shared.Contracts.Usage;
using Brushka.Usage.Application;
using Brushka.Usage.Application.Status.GetChildStatus;
using Brushka.Usage.Application.Status.Models;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;

namespace Brushka.Usage.Api.Status;

internal static class ChildStatusEndpoints
{
    extension(RouteGroupBuilder group)
    {
        public RouteGroupBuilder MapChildStatusEndpoints()
        {
            group
                .MapGet("/children/{childId:guid}/status", Get)
                .RequireAuthorization(UsageAccessPolicies.ParentAccount)
                .WithTags("Children")
                .ProducesAuthErrors()
                .Produces(StatusCodes.Status404NotFound)
                .ProducesProblem(StatusCodes.Status500InternalServerError);
            return group;
        }
    }

    private static async Task<Results<Ok<ChildStatusResponse>, NotFound, ProblemHttpResult>> Get(
        Guid childId,
        IMediator mediator,
        CancellationToken cancellationToken
    )
    {
        var result = await mediator.Send(new GetChildStatusQuery(childId), cancellationToken);
        return result switch
        {
            ChildStatusModel model => TypedResults.Ok(ChildStatusResponseMapper.ToResponse(model)),
            NotFoundError => TypedResults.NotFound(),
            UnknownTimeZoneOfFamilyError => TypedResults.Problem(statusCode: StatusCodes.Status500InternalServerError),
            null => throw new UnreachableException(),
        };
    }
}
