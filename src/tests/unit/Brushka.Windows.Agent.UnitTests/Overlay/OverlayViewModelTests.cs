using Brushka.Windows.Agent.Overlay;
using Microsoft.Extensions.Time.Testing;

namespace Brushka.Windows.Agent.UnitTests.Overlay;

[SetUICulture("en")]
public sealed class OverlayViewModelTests
{
    private ISessionLock _lock = null!;
    private FakeTimeProvider _time = null!;
    private OverlayViewModel _viewModel = null!;

    [SetUp]
    public void SetUp()
    {
        _lock = Substitute.For<ISessionLock>();
        _lock.Lock().Returns(new SessionLockStarted());
        _lock.ClearReceivedCalls();
        _time = new FakeTimeProvider();
        _viewModel = new OverlayViewModel(_lock, _time);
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
        // Arrange
        _time.Advance(TimeSpan.FromSeconds(1));

        // Act
        _viewModel.Act();

        // Assert
        _lock.Received(1).Lock();
        _viewModel.Problem.ShouldBeNull();
    }

    [Test]
    public void Act_DoesNothing_WhenOverlayHasJustOpened()
    {
        // Arrange
        _time.Advance(TimeSpan.FromMilliseconds(999));

        // Act
        _viewModel.Act();

        // Assert
        _lock.DidNotReceive().Lock();
    }

    [Test]
    public void Act_DoesNothing_WhenIgnoredTimeWasJustRestarted()
    {
        // Arrange
        _time.Advance(TimeSpan.FromSeconds(1));
        _viewModel.RestartIgnoredTime();

        // Act
        _viewModel.Act();

        // Assert
        _lock.DidNotReceive().Lock();
    }

    [Test]
    public void Act_TellsWhatToDo_WhenLockFails()
    {
        // Arrange
        RefuseLock();
        var changed = new List<string?>();
        _viewModel.PropertyChanged += (_, e) => changed.Add(e.PropertyName);
        _time.Advance(TimeSpan.FromSeconds(1));

        // Act
        _viewModel.Act();

        // Assert
        _viewModel.Problem.ShouldBe("Windows could not lock the PC. Press Ctrl+Alt+Del to switch user or shut down.");
        changed.ShouldBe(["Problem"]);
    }

    [Test]
    public void Act_LocksAgain_WhenFirstLockFailed()
    {
        // Arrange
        RefuseLock();
        _time.Advance(TimeSpan.FromSeconds(1));
        _viewModel.Act();

        // Act
        _viewModel.Act();

        // Assert
        _lock.Received(2).Lock();
    }

    private void RefuseLock()
    {
        _lock.Lock().Returns(new SessionLockFailedError());
        _lock.ClearReceivedCalls();
    }
}
