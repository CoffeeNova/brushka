using System.Security.Claims;
using Brushka.Shared.Contracts.Panel;
using Brushka.Web.Host.Configuration;
using Brushka.Web.Host.Csrf;
using Brushka.Web.Host.Provider;
using Brushka.Web.Host.Sessions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace Brushka.Web.Host.SignIn;

internal static class AuthEndpoints
{
    private const string RegistrationPrompt = "create";

    extension(IEndpointRouteBuilder endpoints)
    {
        public void MapAuthEndpoints()
        {
            endpoints.MapGet(AuthPaths.Login, SignIn).RequireCsrf(CsrfCheck.None);
            endpoints.MapGet(AuthPaths.Register, Register).RequireCsrf(CsrfCheck.None);
            endpoints
                .MapGet(AuthPaths.User, GetUser)
                .RequireCsrf(CsrfCheck.Header)
                .RequireAuthorization(SessionPolicy.Name);

            endpoints
                .MapPost(AuthPaths.Logout, SignOutEndpoint.SignOut)
                .RequireCsrf(CsrfCheck.Origin)
                .WithMetadata(new WithoutRenewalMetadata());

            endpoints
                .Map($"{AuthPaths.Prefix}/{{**rest}}", () =>
                    TypedResults.Problem(statusCode: StatusCodes.Status404NotFound)
                )
                .RequireCsrf(CsrfCheck.Header);
        }
    }

    private static Task SignIn(
        [FromQuery(Name = AuthPaths.ReturnUrl)] string? returnUrl,
        HttpContext context,
        IProviderDiscovery discovery,
        CancellationToken cancellationToken
    ) => OpenProvider(prompt: null, returnUrl, context, discovery, cancellationToken);

    private static Task Register(
        [FromQuery(Name = AuthPaths.ReturnUrl)] string? returnUrl,
        HttpContext context,
        IProviderDiscovery discovery,
        CancellationToken cancellationToken
    ) => OpenProvider(RegistrationPrompt, returnUrl, context, discovery, cancellationToken);

    private static async Task OpenProvider(
        string? prompt,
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

        var properties = new OpenIdConnectChallengeProperties
        {
            Prompt = prompt,
            RedirectUri = ReturnAddress.Normalize(returnUrl),
        };
        await context.ChallengeAsync(PanelSchemes.OpenIdConnect, properties);
    }

    private static Ok<SignedInParentResponse> GetUser(ClaimsPrincipal user) =>
        TypedResults.Ok(new SignedInParentResponse(user.FindFirstValue(SessionClaims.GivenName)));
}
