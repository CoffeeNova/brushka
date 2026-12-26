using System.Diagnostics;
using Brushka.BuildingBlocks.Api;
using Brushka.BuildingBlocks.Contracts.Errors;
using Brushka.Families.Application;
using Brushka.Families.Application.Families.CreateFamily;
using Brushka.Families.Application.Families.GetFamily;
using Brushka.Families.Application.Families.ListFamilies;
using Brushka.Families.Application.Families.Models;
using Brushka.Shared.Contracts.Families;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;

namespace Brushka.Families.Api.Families;

internal static class FamilyEndpoints
{
    private const string Tag = "Families";

    extension(RouteGroupBuilder group)
    {
        public RouteGroupBuilder MapFamilyEndpoints()
        {
            group
                .MapPost(FamilyRoutes.Families, Create)
                .RequireAuthorization(FamilyPolicies.VerifiedParent)
                .ProducesAuthErrors()
                .ProducesProblem(StatusCodes.Status409Conflict)
                .WithTags(Tag);
            group
                .MapGet(FamilyRoutes.Families, List)
                .RequireAuthorization(FamilyPolicies.ParentAccount)
                .ProducesAuthErrors()
                .WithTags(Tag);
            group
                .MapGet(FamilyRoutes.Family, Get)
                .RequireAuthorization(FamilyPolicies.ParentAccount)
                .ProducesAuthErrors()
                .WithTags(Tag);
            return group;
        }
    }

    private static async Task<Results<Created<FamilyResponse>, ValidationProblem, ProblemHttpResult>> Create(
        CreateFamilyRequest request,
        IMediator mediator,
        CancellationToken cancellationToken
    )
    {
        var result = await mediator.Send(new CreateFamilyCommand(request.Name, request.TimeZone), cancellationToken);
        return result switch
        {
            FamilyModel family => TypedResults.Created(
                $"{ApiRoutes.V1}{FamilyRoutes.Families}/{family.Id}",
                FamilyResponseMapper.ToResponse(family)
            ),
            ValidationError error => ValidationProblems.From(error),
            ConflictError => TypedResults.Problem(statusCode: StatusCodes.Status409Conflict),
            null => throw new UnreachableException(),
        };
    }

    private static async Task<Ok<IReadOnlyList<FamilySummaryResponse>>> List(
        IMediator mediator,
        CancellationToken cancellationToken
    )
    {
        var families = await mediator.Send(new ListFamiliesQuery(), cancellationToken);
        return TypedResults.Ok<IReadOnlyList<FamilySummaryResponse>>([
            .. families.Select(FamilyResponseMapper.ToResponse),
        ]);
    }

    private static async Task<Results<Ok<FamilyResponse>, NotFound>> Get(
        Guid familyId,
        IMediator mediator,
        CancellationToken cancellationToken
    )
    {
        var result = await mediator.Send(new GetFamilyQuery(familyId), cancellationToken);
        return result switch
        {
            FamilyModel family => TypedResults.Ok(FamilyResponseMapper.ToResponse(family)),
            NotFoundError => TypedResults.NotFound(),
            null => throw new UnreachableException(),
        };
    }
}
