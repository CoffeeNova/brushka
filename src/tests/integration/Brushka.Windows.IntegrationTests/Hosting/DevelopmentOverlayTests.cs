#if DEBUG
using Brushka.Windows.Application.Broadcasting;
using Brushka.Windows.Application.Overlay;
using Brushka.Windows.Service.Hosting;
using Brushka.Windows.UnitTests.Agents;
using static Brushka.Windows.UnitTests.Support.Waiting;

namespace Brushka.Windows.IntegrationTests.Hosting;

public sealed class DevelopmentOverlayTests
{
    [Test]
    public async Task ExecuteAsync_ShowsAndHides_WhenTimePasses()
    {
        // Arrange
        var overlay = new SessionOverlay(new LatestValueBroadcaster<OverlayOrder>());
        var time = new RecordingTimeProvider();
        using var service = NewService(overlay, time);
        await using var orders = overlay.Watch(Token).GetAsyncEnumerator(Token);

        // Act
        await service.StartAsync(Token);
        var first = await PassDelay(time, orders);
        var second = await PassDelay(time, orders);
        var third = await PassDelay(time, orders);
        await service.StopAsync(Token);

        // Assert
        new[] { first, second, third }.ShouldBe([(10, true), (30, false), (10, true)]);
    }

    private static CancellationToken Token => TestContext.CurrentContext.CancellationToken;

    private static DevelopmentOverlay NewService(ISessionOverlay overlay, TimeProvider time)
    {
        var overlays = Substitute.For<IOverlayOrders>();
        overlays.ForDevelopment().Returns(overlay);
        return new DevelopmentOverlay(overlays, time);
    }

    private static async Task<(double, bool)> PassDelay(
        RecordingTimeProvider time,
        IAsyncEnumerator<OverlayOrder> orders
    )
    {
        var delay = await time.WaitForDelay(Token);
        time.Advance(delay);
        var order = await Next(orders);
        return (delay.TotalSeconds, order.IsShown);
    }
}
#endif
