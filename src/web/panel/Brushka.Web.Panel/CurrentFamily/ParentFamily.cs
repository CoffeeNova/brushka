using System.Diagnostics;
using Brushka.Shared.Contracts.Families;
using Brushka.Web.Panel.Api;

namespace Brushka.Web.Panel.CurrentFamily;

// No lock: the browser runs the panel on one thread.
internal sealed class ParentFamily : IParentFamily
{
    private const string FamiliesPath = "/api/v1/families";

    private readonly IApiClient _api;
    private ParentFamilyResult? _kept;
    private Task<ParentFamilyResult>? _load;
    private int _changes;

    public ParentFamily(IApiClient api)
    {
        _api = api;
    }

    public async Task<ParentFamilyResult> Get(CancellationToken cancellationToken)
    {
        if (_kept is { } kept)
            return kept;

        if (_load is null or { IsCompleted: true })
            _load = Load(_changes);
        return await _load.WaitAsync(cancellationToken);
    }

    public void ReportChange()
    {
        _changes++;
        _kept = null;
        _load = null;
    }

    // Without the token of a caller: other callers may wait for the same load.
    private async Task<ParentFamilyResult> Load(int changes)
    {
        var result = await LoadFirstFamily(CancellationToken.None);
        if (result is FamilyResponse or NoFamilyYet && changes == _changes)
            _kept = result;
        return result;
    }

    private async Task<ParentFamilyResult> LoadFirstFamily(CancellationToken cancellationToken)
    {
        var request = CreateRequest(FamiliesPath, "families.list");
        var answer = await _api.Send<IReadOnlyList<FamilySummaryResponse>>(request, cancellationToken);
        return answer switch
        {
            ApiContent<IReadOnlyList<FamilySummaryResponse>> { Value: [var first, ..] } => await LoadFamily(
                first.Id,
                cancellationToken
            ),
            ApiContent<IReadOnlyList<FamilySummaryResponse>> => new NoFamilyYet(),
            SessionLostError lost => lost,
            ServiceUnavailableError or RequestRefusedError => new ServiceUnavailableError(),
            null => throw new UnreachableException(),
        };
    }

    // The family can disappear after the list was read. The next try starts from the list again.
    private async Task<ParentFamilyResult> LoadFamily(Guid familyId, CancellationToken cancellationToken)
    {
        var request = CreateRequest($"{FamiliesPath}/{familyId}", "families.get");
        var answer = await _api.Send<FamilyResponse>(request, cancellationToken);
        return answer switch
        {
            ApiContent<FamilyResponse> family => family.Value,
            SessionLostError lost => lost,
            ServiceUnavailableError or RequestRefusedError => new ServiceUnavailableError(),
            null => throw new UnreachableException(),
        };
    }

    private static ApiRequest CreateRequest(string address, string operation) =>
        new()
        {
            Method = HttpMethod.Get,
            Uri = new Uri(address, UriKind.Relative),
            Operation = operation,
        };
}
