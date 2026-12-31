using System.Net;
using Brushka.E2ETests.Support.Stack;
using Brushka.Web.E2ETests.Scenarios;

namespace Brushka.Web.E2ETests.Checks;

public sealed class PanelStackProbeTests
{
    private static readonly StackAddresses _addresses = new(
        new Uri("http://localhost:8080"),
        new Uri("http://localhost:8025"),
        new Uri("http://localhost:5081")
    );

    [Test]
    public async Task FindUnavailableReason_NamesPanelHost_WhenPanelHostIsNotReady()
    {
        // Arrange
        using var http = new HttpClient(new ProbeHandler(unavailablePort: 5090));

        // Act
        var reason = await PanelStackProbe.FindUnavailableReason(_addresses, http, CancellationToken.None);

        // Assert
        reason.ShouldNotBeNull().ShouldContain("http://localhost:5090/health/ready");
    }

    [Test]
    public async Task FindUnavailableReason_NamesApi_WhenApiIsNotReady()
    {
        // Arrange
        using var http = new HttpClient(new ProbeHandler(unavailablePort: 5081));

        // Act
        var reason = await PanelStackProbe.FindUnavailableReason(_addresses, http, CancellationToken.None);

        // Assert
        reason.ShouldNotBeNull().ShouldContain("http://localhost:5081/health/ready");
    }

    [Test]
    public async Task FindUnavailableReason_ReturnsNull_WhenServicesAreAvailable()
    {
        // Arrange
        using var http = new HttpClient(new ProbeHandler());

        // Act
        var reason = await PanelStackProbe.FindUnavailableReason(_addresses, http, CancellationToken.None);

        // Assert
        reason.ShouldBeNull();
    }

    private sealed class ProbeHandler : HttpMessageHandler
    {
        private readonly int? _unavailablePort;

        public ProbeHandler(int? unavailablePort = null)
        {
            _unavailablePort = unavailablePort;
        }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken
        ) =>
            Task.FromResult(
                new HttpResponseMessage(
                    request.RequestUri!.Port == _unavailablePort ? HttpStatusCode.ServiceUnavailable : HttpStatusCode.OK
                )
            );
    }
}
