#if DEBUG
using Brushka.Windows.Application.Broadcasting;
using Brushka.Windows.Application.Overlay;
using Brushka.Windows.Service.Hosting;
using Brushka.Windows.UnitTests.Agents;

namespace Brushka.Windows.IntegrationTests.Hosting;

public sealed class DevelopmentOverlayTests
{
    [Test]
    public async Task ExecuteAsync_ShowsAndHides_WhenTimePasses()
    {
        // Arrange
        var overlay = new SessionOverlay(new LatestValueBroadcaster<OverlayOrder>());
        var overlays = Substitute.For<IOverlayOrders>();
        overlays.ForDevelopment().Returns(overlay);
        var time = new RecordingTimeProvider();
        using var service = new DevelopmentOverlay(overlays, time);
        await using var orders = overlay.Watch(Token).GetAsyncEnumerator(Token);

        // Act
        await service.StartAsync(Token);
        var hidden = await PassDelay(time);
        var first = await Next(orders);
        var shown = await PassDelay(time);
        var second = await Next(orders);
        var hiddenAgain = await PassDelay(time);
        var third = await Next(orders);
        await service.StopAsync(Token);

        // Assert
        new[] { hidden, shown, hiddenAgain }.ShouldBe([10, 30, 10]);
        new[] { first.IsShown, second.IsShown, third.IsShown }.ShouldBe([true, false, true]);
    }

    private static CancellationToken Token => TestContext.CurrentContext.CancellationToken;

    private static async Task<double> PassDelay(RecordingTimeProvider time)
    {
        var delay = await time.WaitForDelay(Token);
        time.Advance(delay);
        return delay.TotalSeconds;
    }

    private static async Task<OverlayOrder> Next(IAsyncEnumerator<OverlayOrder> orders)
    {
        var moved = await orders.MoveNextAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(5), Token);
        moved.ShouldBeTrue();
        return orders.Current;
    }
}
#endif
