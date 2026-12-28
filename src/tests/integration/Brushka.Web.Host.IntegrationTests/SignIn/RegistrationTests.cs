using System.Net;
using Microsoft.AspNetCore.WebUtilities;

namespace Brushka.Web.Host.IntegrationTests.SignIn;

public sealed class RegistrationTests
{
    private PanelTestHost _host;

    [OneTimeSetUp]
    public async Task StartHost() => _host = await PanelTestHost.Start();

    [OneTimeTearDown]
    public async Task StopHost() => await _host.DisposeAsync();

    [Test]
    public async Task GetRegister_AsksProviderForRegistration_WhenOpened()
    {
        // Act
        using var response = await _host.NewBrowser().Navigate("/auth/register");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Redirect);
        response.Headers.CacheControl.ShouldNotBeNull().NoStore.ShouldBeTrue();
        var location = response.Headers.Location.ShouldNotBeNull();
        location.GetLeftPart(UriPartial.Path).ShouldBe($"{_host.Provider.Address}/authorize");
        var query = QueryHelpers.ParseQuery(location.Query);
        query["prompt"].ToString().ShouldBe("create");
        query["code_challenge_method"].ToString().ShouldBe("S256");
        query["state"].ToString().ShouldNotBeEmpty();
    }

    [Test]
    public async Task GetRegister_CreatesSession_WhenProviderAccepts()
    {
        // Arrange
        var browser = _host.NewBrowser();
        var callback = await browser.StartRegistration("/family");

        // Act
        using var response = await browser.Navigate(callback);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Redirect);
        response.Headers.Location.ShouldNotBeNull().OriginalString.ShouldBe("/family");
        await browser.AssertSignedIn();
    }

    [Test]
    public async Task GetRegister_ReturnsToStart_WhenAddressIsForeign()
    {
        // Arrange
        var browser = _host.NewBrowser();
        var callback = await browser.StartRegistration("https://evil.test/");

        // Act
        using var response = await browser.Navigate(callback);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Redirect);
        response.Headers.Location.ShouldNotBeNull().OriginalString.ShouldBe("/");
    }

    [Test]
    public async Task GetRegister_ReturnsToPanel_WhenProviderIsUnavailable()
    {
        // Arrange
        await using var host = await PanelTestHost.Start();
        host.Provider.DiscoveryAvailable = false;

        // Act
        using var response = await host.NewBrowser().Navigate("/auth/register");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Redirect);
        response.Headers.Location.ShouldNotBeNull().OriginalString.ShouldBe("/?signIn=failed");
    }

    [Test]
    public async Task GetRegister_LogsNoPersonalDataOrTokens_WhenItSucceeds()
    {
        // Arrange
        var browser = _host.NewBrowser();
        var callback = await browser.StartRegistration();

        // Act
        using var response = await browser.Navigate(callback);

        // Assert
        await browser.AssertSignedIn();
        _host.AssertLogsArePrivate(browser);
    }
}
