using System.Security.Claims;
using Brushka.Shared.Contracts.Panel;
using Brushka.Web.Host.Configuration;
using Brushka.Web.Host.Csrf;
using Brushka.Web.Host.Provider;
using Brushka.Web.Host.Sessions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Brushka.Web.Host.SignIn;

internal static class AuthEndpoints
{
    public const string PathPrefix = "/auth";

    extension(IEndpointRouteBuilder endpoints)
    {
        public void MapAuthEndpoints()
        {
            var auth = endpoints.MapGroup(PathPrefix);

            auth.MapGet("/login", SignIn).RequireCsrf(CsrfCheck.None);
            auth.MapGet("/user", GetUser).RequireCsrf(CsrfCheck.Header).RequireAuthorization(SessionPolicy.Name);

            auth.MapPost("/logout", SignOutEndpoint.SignOut)
                .RequireCsrf(CsrfCheck.Origin)
                .WithMetadata(new WithoutRenewalMetadata());

            auth.Map("/{**rest}", () => TypedResults.Problem(statusCode: StatusCodes.Status404NotFound))
                .RequireCsrf(CsrfCheck.Header);
        }
    }

    private static async Task SignIn(
        string? returnUrl,
        HttpContext context,
        IProviderDiscovery discovery,
        CancellationToken cancellationToken
    )
    {
        if (!await discovery.IsAvailable(cancellationToken))
        {
            context.Response.Redirect(PanelPages.SignInFailed);
            return;
        }

        var properties = new AuthenticationProperties { RedirectUri = ReturnAddress.Normalize(returnUrl) };
        await context.ChallengeAsync(PanelSchemes.OpenIdConnect, properties);
    }

    private static Ok<SignedInParentResponse> GetUser(ClaimsPrincipal user) =>
        TypedResults.Ok(new SignedInParentResponse(user.FindFirstValue(SessionClaims.GivenName)));
}
