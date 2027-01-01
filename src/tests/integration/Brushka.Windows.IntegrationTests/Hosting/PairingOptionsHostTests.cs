using Brushka.Windows.Service.Bootstrap;
using Microsoft.Extensions.Options;

namespace Brushka.Windows.IntegrationTests.Hosting;

[NonParallelizable]
public sealed class PairingOptionsHostTests
{
    private ServiceHostFolders _folders = null!;

    [SetUp]
    public void SetUp() => _folders = new ServiceHostFolders();

    [TearDown]
    public void TearDown() => _folders.Dispose();

    [Test]
    public async Task StartAsync_Throws_WhenConfirmationPageIsMissing()
    {
        // Arrange
        var token = TestContext.CurrentContext.CancellationToken;
        await _folders.WriteAppSettings(
            $$"""{ "Server": { "BaseUrl": "{{ServiceHostFolders.UnreachableServer}}" } }""",
            token
        );
        using var host = ServiceHostFactory.CreateBuilder([], _folders.Paths).Build();

        // Act and Assert
        var exception = await Should.ThrowAsync<OptionsValidationException>(() => host.StartAsync(token));
        exception.Message.ShouldContain("Pairing:ConfirmationPage");
    }
}
