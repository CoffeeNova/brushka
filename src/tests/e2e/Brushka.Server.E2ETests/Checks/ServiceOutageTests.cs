using Brushka.E2ETests.Support.Stack;

namespace Brushka.Server.E2ETests.Checks;

public sealed class ServiceOutageTests
{
    [Test]
    public async Task Begin_GivesStopOwnTimeLimit_WhenOutageBegins()
    {
        // Arrange
        CancellationToken stopToken = default;

        // Act
        await using var outage = await ServiceOutage.Begin(
            token =>
            {
                stopToken = token;
                return Task.CompletedTask;
            },
            _ => Task.CompletedTask
        );

        // Assert
        stopToken.CanBeCanceled.ShouldBeTrue();
    }

    [Test]
    public async Task DisposeAsync_StartsService_WhenOutageIsOpen()
    {
        // Arrange
        List<bool> startsCancelled = [];
        var outage = await ServiceOutage.Begin(_ => Task.CompletedTask, Start(startsCancelled));

        // Act
        await outage.DisposeAsync();

        // Assert
        startsCancelled.ShouldBe([false]);
    }

    [Test]
    public async Task Begin_StartsService_WhenStopFails()
    {
        // Arrange
        List<bool> startsCancelled = [];
        var failure = new InvalidOperationException("stop failed");

        // Act and Assert
        var error = await Should.ThrowAsync<InvalidOperationException>(() =>
            ServiceOutage.Begin(_ => Task.FromException(failure), Start(startsCancelled))
        );
        error.ShouldBeSameAs(failure);
        startsCancelled.ShouldBe([false]);
    }

    [Test]
    public async Task DisposeAsync_StartsServiceOnce_WhenOutageEnded()
    {
        // Arrange
        List<bool> startsCancelled = [];
        var outage = await ServiceOutage.Begin(_ => Task.CompletedTask, Start(startsCancelled));
        await outage.End();

        // Act
        await outage.DisposeAsync();

        // Assert
        startsCancelled.Count.ShouldBe(1);
    }

    private static Func<CancellationToken, Task> Start(List<bool> startsCancelled) =>
        token =>
        {
            startsCancelled.Add(token.IsCancellationRequested);
            return Task.CompletedTask;
        };
}
