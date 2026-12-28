using Brushka.Web.Panel.Session;
using Bunit;
using Bunit.TestDoubles;
using Microsoft.Extensions.DependencyInjection;

namespace Brushka.Web.Panel.UnitTests.Session;

public sealed class SignInPagesTests
{
    private const string ReturnUrl = "returnUrl=%2Fdevices%3Fcode%3DAB%2526CD";

    private BunitContext _context;
    private BunitNavigationManager _navigation;
    private SignInPages _pages;

    [SetUp]
    public void OpenDeepLink()
    {
        _context = new BunitContext();
        _navigation = _context.Services.GetRequiredService<BunitNavigationManager>();
        _navigation.NavigateTo("/devices?code=AB%26CD");
        _pages = new SignInPages(_navigation);
    }

    [TearDown]
    public async Task DisposeContext() => await _context.DisposeAsync();

    [Test]
    public void OpenSignIn_LoadsLoginPage_WhenCalled()
    {
        // Act
        _pages.OpenSignIn();

        // Assert
        AssertLoaded($"/auth/login?{ReturnUrl}");
    }

    [Test]
    public void OpenRegistration_LoadsRegistrationPage_WhenCalled()
    {
        // Act
        _pages.OpenRegistration();

        // Assert
        AssertLoaded($"/auth/register?{ReturnUrl}");
    }

    private void AssertLoaded(string address)
    {
        var newest = _navigation.History.First();
        newest.Uri.ShouldBe(address);
        newest.Options.ForceLoad.ShouldBeTrue();
    }
}
