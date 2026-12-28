using Brushka.Web.Panel.Api;
using Brushka.Web.Panel.Bootstrap;
using Brushka.Web.Panel.CurrentFamily;
using Microsoft.Extensions.DependencyInjection;

namespace Brushka.Web.Panel.UnitTests.Bootstrap;

public sealed class PanelBootstrapTests
{
    [Test]
    public async Task AddPanel_SetsTimeoutOfThirtySeconds_WhenClientIsRegistered()
    {
        // Arrange
        await using var services = new ServiceCollection().AddPanel("https://panel.test/").BuildServiceProvider();

        // Act
        using var http = services.GetRequiredService<IHttpClientFactory>().CreateClient(nameof(IApiClient));

        // Assert
        http.Timeout.ShouldBe(TimeSpan.FromSeconds(30));
    }

    [Test]
    public void AddPanel_SharesParentFamily_WhenItIsResolvedAgain()
    {
        // Arrange
        using var services = new ServiceCollection().AddPanel("https://panel.test/").BuildServiceProvider();
        var first = services.GetRequiredService<IParentFamily>();

        // Act
        var second = services.GetRequiredService<IParentFamily>();

        // Assert
        second.ShouldBeSameAs(first);
    }
}
