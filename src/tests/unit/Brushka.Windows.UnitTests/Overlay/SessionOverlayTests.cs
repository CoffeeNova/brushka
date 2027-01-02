using Brushka.Windows.Application.Broadcasting;
using Brushka.Windows.Application.Overlay;

namespace Brushka.Windows.UnitTests.Overlay;

public sealed class SessionOverlayTests
{
    private SessionOverlay _overlay = null!;

    [SetUp]
    public void SetUp() => _overlay = new SessionOverlay(new LatestValueBroadcaster<OverlayOrder>());

    [Test]
    public async Task Watch_ReturnsNothing_WhenNothingWasOrdered()
    {
        // Arrange
        await using var orders = Subscribe();

        // Act
        var pending = Next(orders);
        var wasPending = !pending.IsCompleted;
        _overlay.Show();
        await pending;

        // Assert
        wasPending.ShouldBeTrue();
    }

    [Test]
    public async Task Watch_ReturnsLatestOrder_WhenSubscribedAfterShow()
    {
        // Arrange
        _overlay.Show();
        await using var orders = Subscribe();

        // Act
        var order = await Next(orders);

        // Assert
        order.ShouldBe(new OverlayOrder(true));
    }

    [Test]
    public void Confirm_SetsConfirmed_WhenShown()
    {
        // Arrange
        _overlay.Show();

        // Act
        _overlay.Confirm();

        // Assert
        _overlay.IsConfirmed.ShouldBeTrue();
    }

    [Test]
    public void Confirm_IsIgnored_WhenNothingWasOrdered()
    {
        // Act
        _overlay.Confirm();

        // Assert
        _overlay.IsConfirmed.ShouldBeFalse();
    }

    [Test]
    public void Confirm_IsIgnored_WhenHidden()
    {
        // Arrange
        _overlay.Show();
        _overlay.Hide();

        // Act
        _overlay.Confirm();

        // Assert
        _overlay.IsConfirmed.ShouldBeFalse();
    }

    [Test]
    public void Hide_WithdrawsConfirmation_WhenConfirmed()
    {
        // Arrange
        _overlay.Show();
        _overlay.Confirm();

        // Act
        _overlay.Hide();

        // Assert
        _overlay.IsConfirmed.ShouldBeFalse();
    }

    [Test]
    public void Show_KeepsConfirmation_WhenAlreadyShown()
    {
        // Arrange
        _overlay.Show();
        _overlay.Confirm();

        // Act
        _overlay.Show();

        // Assert
        _overlay.IsConfirmed.ShouldBeTrue();
    }

    [Test]
    public void Show_NeedsNewConfirmation_WhenHiddenBefore()
    {
        // Arrange
        _overlay.Show();
        _overlay.Confirm();
        _overlay.Hide();

        // Act
        _overlay.Show();

        // Assert
        _overlay.IsConfirmed.ShouldBeFalse();
    }

    [Test]
    public async Task WithdrawConfirmation_KeepsOrder_WhenShown()
    {
        // Arrange
        _overlay.Show();
        _overlay.Confirm();

        // Act
        _overlay.WithdrawConfirmation();

        // Assert
        _overlay.IsConfirmed.ShouldBeFalse();
        await using var orders = Subscribe();
        var order = await Next(orders);
        order.ShouldBe(new OverlayOrder(true));
    }

    private static CancellationToken Token => TestContext.CurrentContext.CancellationToken;

    private static async Task<OverlayOrder> Next(IAsyncEnumerator<OverlayOrder> orders)
    {
        var moved = await orders.MoveNextAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(5), Token);
        moved.ShouldBeTrue();
        return orders.Current;
    }

    private IAsyncEnumerator<OverlayOrder> Subscribe() => _overlay.Watch(Token).GetAsyncEnumerator(Token);
}
