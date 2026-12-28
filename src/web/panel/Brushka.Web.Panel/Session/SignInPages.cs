using Brushka.Shared.Contracts.Panel;
using Microsoft.AspNetCore.Components;

namespace Brushka.Web.Panel.Session;

internal sealed class SignInPages : ISignInPages
{
    private readonly NavigationManager _navigation;

    public SignInPages(NavigationManager navigation)
    {
        _navigation = navigation;
    }

    public void OpenSignIn() => Open(AuthPaths.Login);

    public void OpenRegistration() => Open(AuthPaths.Register);

    private void Open(string path)
    {
        var returnUrl = Uri.EscapeDataString(ReturnAddress.From(_navigation.Uri));
        _navigation.NavigateTo($"{path}?{AuthPaths.ReturnUrl}={returnUrl}", forceLoad: true);
    }
}
