using Brushka.Windows.Agent.Overlay;

namespace Brushka.Windows.Agent.UnitTests.Overlay;

[SetUICulture("en")]
public sealed class OverlayViewModelTests
{
    private ISessionLock _lock = null!;
    private OverlayViewModel _viewModel = null!;

    [SetUp]
    public void SetUp()
    {
        _lock = Substitute.For<ISessionLock>();
        _lock.Lock().Returns(new SessionLockStarted());
        _lock.ClearReceivedCalls();
        _viewModel = new OverlayViewModel(_lock);
    }

    [Test]
    public void Heading_IsLocalized_WhenLanguageIsEnglish()
    {
        // Act
        var heading = _viewModel.Heading;

        // Assert
        heading.ShouldBe("Time is up for today");
        _viewModel.Text.ShouldBe("Your screen time for today is used up.");
        _viewModel.ActionText.ShouldBe("Switch user or shut down");
    }

    [Test]
    public void Act_LocksSession_WhenPressed()
    {
        // Act
        _viewModel.Act();

        // Assert
        _lock.Received(1).Lock();
    }

    [Test]
    public void Act_LocksAgain_WhenFirstLockFailed()
    {
        // Arrange
        _lock.Lock().Returns(new SessionLockFailedError(5));
        _lock.ClearReceivedCalls();
        _viewModel.Act();

        // Act
        _viewModel.Act();

        // Assert
        _lock.Received(2).Lock();
    }
}
