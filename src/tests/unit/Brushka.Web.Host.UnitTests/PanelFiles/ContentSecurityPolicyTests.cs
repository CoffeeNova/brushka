using Brushka.Web.Host.PanelFiles;

namespace Brushka.Web.Host.UnitTests.PanelFiles;

public sealed class ContentSecurityPolicyTests
{
    [Test]
    public void Create_ReturnsPolicy_WhenHostIsDeployed()
    {
        // Act
        var policy = ContentSecurityPolicy.Create("https://id.example/tenant");

        // Assert
        policy.ShouldBe(
            "default-src 'self'; script-src 'self' 'wasm-unsafe-eval'; style-src 'self'; img-src 'self'; "
                + "connect-src 'self'; form-action 'self' https://id.example; base-uri 'self'; object-src 'none'; "
                + "frame-ancestors 'none'"
        );
    }

    [Test]
    public void Create_KeepsPort_WhenAuthorityHasOne()
    {
        // Act
        var policy = ContentSecurityPolicy.Create("http://localhost:8080");

        // Assert
        policy.Split("; ").ShouldContain("form-action 'self' http://localhost:8080");
    }

    [Test]
    public void CreateForDevelopment_AllowsLocalConnections_WhenComparedWithDeployed()
    {
        // Arrange
        const string Authority = "https://id.example";
        var deployed = ContentSecurityPolicy.Create(Authority).Split("; ");

        // Act
        var policy = ContentSecurityPolicy.CreateForDevelopment(Authority).Split("; ");

        // Assert
        policy.Except(deployed).ShouldBe(["connect-src 'self' http://localhost:* ws://localhost:*"]);
        deployed.Except(policy).ShouldBe(["connect-src 'self'"]);
    }
}
