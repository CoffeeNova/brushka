using System.Net;
using Brushka.Server.E2ETests.Api;
using Brushka.Server.E2ETests.Scenarios;

namespace Brushka.Server.E2ETests.Checks;

public sealed class FamilySetupTests
{
    [Test]
    public async Task CreateParentAccount_NamesBootstrap_WhenApiRefusesToken()
    {
        // Arrange
        using var http = new HttpClient(new RefusingHandler());
        var api = new ApiClient(http, new Uri("http://localhost:5081"));

        // Act and Assert
        var error = await Should.ThrowAsync<InvalidOperationException>(() =>
            FamilySetup.CreateParentAccount(api, "secret-token", CancellationToken.None)
        );
        error.Message.ShouldContain("apply");
        error.Message.ShouldContain("api");
        error.Message.ShouldNotContain("secret-token");
    }

    private sealed class RefusingHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken
        ) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.Unauthorized));
    }
}
