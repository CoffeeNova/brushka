using System.Diagnostics;
using Brushka.Shared.Contracts.Identity.Parents;
using Brushka.Shared.Contracts.Panel;
using Brushka.Web.Panel.Api;

namespace Brushka.Web.Panel.Session;

internal sealed class SessionStarter : ISessionStarter
{
    private const string ParentsPath = "/api/v1/parents";

    private readonly IApiClient _api;
    private readonly ISessionStatusWriter _state;

    public SessionStarter(IApiClient api, ISessionStatusWriter state)
    {
        _api = api;
        _state = state;
    }

    public async Task Start(CancellationToken cancellationToken)
    {
        _state.Set(new SessionStarting());
        var status = await FindSession(cancellationToken);
        _state.Set(status);
    }

    private async Task<SessionStatus> FindSession(CancellationToken cancellationToken)
    {
        var user = await _api.Send(UserRequest(), PanelJsonContext.Default.SignedInParentResponse, cancellationToken);
        return user switch
        {
            ApiReplied<SignedInParentResponse> parent => await PrepareAccount(parent.Value.Name, cancellationToken),
            SessionLostError => new SignedOut(),
            ServiceUnavailableError or RequestRefusedError => new ServiceUnavailable(),
            null => throw new UnreachableException(),
        };
    }

    // Other API calls need the account, so nobody is signed in before it exists.
    private async Task<SessionStatus> PrepareAccount(string? name, CancellationToken cancellationToken)
    {
        var account = await _api.Send(AccountRequest(), PanelJsonContext.Default.ParentResponse, cancellationToken);
        return account switch
        {
            ApiReplied<ParentResponse> => new SignedIn(name),
            SessionLostError => new SessionEnded(),
            ServiceUnavailableError or RequestRefusedError => new ServiceUnavailable(),
            null => throw new UnreachableException(),
        };
    }

    private static ApiRequest UserRequest() => ApiRequest.Create(HttpMethod.Get, AuthPaths.User, "session.user");

    private static ApiRequest AccountRequest() => ApiRequest.Create(HttpMethod.Post, ParentsPath, "parents.register");
}
