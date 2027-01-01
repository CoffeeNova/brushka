using Brushka.Windows.Agent.Reset;

namespace Brushka.Windows.Agent.UnitTests.Reset;

public sealed class ResetLauncherTests
{
    private static readonly TimeSpan _limit = TimeSpan.FromSeconds(5);

    private IElevation _elevation = null!;
    private ManualResetEventSlim _answered = null!;
    private ResetLauncher _launcher = null!;

    [SetUp]
    public void SetUp()
    {
        _elevation = Substitute.For<IElevation>();
        _answered = new ManualResetEventSlim();
        _launcher = new ResetLauncher(_elevation);
    }

    [TearDown]
    public void TearDown() => _answered.Dispose();

    [Test]
    public async Task Start_ReturnsBeforeElevationIsAnswered_WhenCalledOnUiThread()
    {
        // Arrange
        HoldDialog();

        // Act
        var starting = _launcher.Start();
        var wasPending = !starting.IsCompleted;
        _answered.Set();
        await starting.WaitAsync(_limit);

        // Assert
        wasPending.ShouldBeTrue();
        _elevation.Received(1).Start("--reset-pairing");
    }

    [Test]
    public async Task Start_StartsOnce_WhenCalledTwiceWhileDialogIsOpen()
    {
        // Arrange
        HoldDialog();
        var first = _launcher.Start();

        // Act
        var second = _launcher.Start();
        var wasDone = second.IsCompletedSuccessfully;
        _answered.Set();
        await first.WaitAsync(_limit);

        // Assert
        wasDone.ShouldBeTrue();
        _elevation.ReceivedWithAnyArgs(1).Start(default!);
    }

    [Test]
    public async Task Start_StartsAgain_WhenFirstWasDeclined()
    {
        // Arrange
        _elevation.Start(default!).ReturnsForAnyArgs(new ElevationDeclinedError());
        await _launcher.Start();

        // Act
        await _launcher.Start();

        // Assert
        _elevation.ReceivedWithAnyArgs(2).Start(default!);
    }

    private void HoldDialog() =>
        _elevation
            .Start(default!)
            .ReturnsForAnyArgs(_ =>
            {
                _answered.Wait(_limit);
                return new ElevatedStarted();
            });
}
