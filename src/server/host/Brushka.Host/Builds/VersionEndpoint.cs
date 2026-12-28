using System.Reflection;
using Brushka.BuildingBlocks.Api;
using Brushka.Shared.Contracts.Versions;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Brushka.Host.Builds;

internal static class VersionEndpoint
{
    private const string Tag = "Version";

    private static readonly VersionResponse _version = new(BuildCommit.Parse(InformationalVersion()));

    extension(IEndpointRouteBuilder endpoints)
    {
        public void MapVersionEndpoint() =>
            endpoints.MapGet($"{ApiRoutes.V1}/version", GetVersion).AllowAnonymous().WithTags(Tag);
    }

    private static Ok<VersionResponse> GetVersion() => TypedResults.Ok(_version);

    private static string? InformationalVersion() =>
        typeof(VersionEndpoint)
            .Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()
            ?.InformationalVersion;
}
