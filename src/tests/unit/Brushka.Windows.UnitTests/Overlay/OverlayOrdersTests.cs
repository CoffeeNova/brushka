using Brushka.Windows.Application.Broadcasting;
using Brushka.Windows.Application.Overlay;
using static Brushka.Windows.UnitTests.Sessions.TestSessions;

namespace Brushka.Windows.UnitTests.Overlay;

public sealed class OverlayOrdersTests
{
    private OverlayOrders _orders = null!;

    [SetUp]
    public void SetUp()
    {
        var overlays = Substitute.For<ISessionOverlayFactory>();
        overlays.Create().Returns(_ => new SessionOverlay(new LatestValueBroadcaster<OverlayOrder>()));
        _orders = new OverlayOrders(overlays);
    }

    [Test]
    public void OfSignIn_ReturnsSameOverlay_WhenSignInIsSame()
    {
        // Act
        var first = _orders.OfSignIn(1, SidA);
        var second = _orders.OfSignIn(1, SidA);

        // Assert
        second.ShouldBeSameAs(first);
    }

    [TestCase(2, SidA)]
    [TestCase(1, SidB)]
    public void OfSignIn_ReturnsOtherOverlay_WhenSessionOrUserDiffers(int sessionId, string userSid)
    {
        // Act
        var first = _orders.OfSignIn(1, SidA);
        var other = _orders.OfSignIn(sessionId, userSid);

        // Assert
        other.ShouldNotBeSameAs(first);
    }

    [Test]
    public void OfSignIn_ReturnsNewOverlay_WhenSignInWasForgotten()
    {
        // Arrange
        var old = _orders.OfSignIn(1, SidA);
        old.Show();
        _orders.Forget(1, SidA);

        // Act
        var overlay = _orders.OfSignIn(1, SidA);
        overlay.Confirm();

        // Assert
        overlay.ShouldNotBeSameAs(old);
        overlay.IsConfirmed.ShouldBeFalse();
    }

    [Test]
    public void Forget_DoesNothing_WhenSignInIsUnknown()
    {
        // Arrange
        var known = _orders.OfSignIn(1, SidA);

        // Act
        _orders.Forget(2, SidA);

        // Assert
        _orders.OfSignIn(1, SidA).ShouldBeSameAs(known);
    }

    [Test]
    public void ForDevelopment_ReturnsOverlayOfItsOwn_WhenCalledTwice()
    {
        // Act
        var first = _orders.ForDevelopment();
        var second = _orders.ForDevelopment();

        // Assert
        second.ShouldBeSameAs(first);
        _orders.OfSignIn(0, SidA).ShouldNotBeSameAs(first);
    }
}
