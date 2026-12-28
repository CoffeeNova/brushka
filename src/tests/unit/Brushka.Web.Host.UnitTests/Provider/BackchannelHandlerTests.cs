using System.Net;
using Brushka.Web.Host.Configuration;
using Brushka.Web.Host.Provider;
using Microsoft.Extensions.Options;

namespace Brushka.Web.Host.UnitTests.Provider;

public sealed class BackchannelHandlerTests
{
    [Test]
    public async Task SendAsync_SendsToBackchannelWithIssuerHost_WhenRequestTargetsAuthority()
    {
        // Act
        var sent = await Send("http://identity-proxy:8080", "http://localhost:8080/oauth/v2/keys?x=1");

        // Assert
        sent.Address.ShouldBe("http://identity-proxy:8080/oauth/v2/keys?x=1");
        sent.Host.ShouldBe("localhost:8080");
    }

    [TestCase(null)]
    [TestCase("")]
    public async Task SendAsync_KeepsRequest_WhenBackchannelIsNotSet(string? backchannel)
    {
        // Act
        var sent = await Send(backchannel, "http://localhost:8080/oauth/v2/keys");

        // Assert
        sent.ShouldBe(new SentRequest("http://localhost:8080/oauth/v2/keys", Host: null));
    }

    [TestCase("http://localhost:9090/oauth/v2/keys")]
    [TestCase("https://localhost:8080/oauth/v2/keys")]
    [TestCase("http://attacker.example:8080/oauth/v2/keys")]
    public async Task SendAsync_KeepsRequest_WhenRequestTargetsAnotherOrigin(string address)
    {
        // Act
        var sent = await Send("http://identity-proxy:8080", address);

        // Assert
        sent.ShouldBe(new SentRequest(address, Host: null));
    }

    private static async Task<SentRequest> Send(string? backchannel, string address)
    {
        var options = new OidcOptions
        {
            Authority = "http://localhost:8080",
            ClientId = "web-panel",
            ClientSecret = "secret",
            AudienceScope = "urn:test:audience",
            BackchannelAddress = backchannel,
        };
        using var inner = new RecordingHandler();
        using var handler = new BackchannelHandler(Options.Create(options));
        handler.InnerHandler = inner;
        using var invoker = new HttpMessageInvoker(handler);
        using var request = new HttpRequestMessage(HttpMethod.Get, address);
        using var response = await invoker.SendAsync(request, CancellationToken.None);
        return inner.Sent.ShouldNotBeNull();
    }

    private sealed record SentRequest(string Address, string? Host);

    private sealed class RecordingHandler : HttpMessageHandler
    {
        public SentRequest? Sent { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken
        )
        {
            Sent = new SentRequest(request.RequestUri!.AbsoluteUri, request.Headers.Host);
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
        }
    }
}
