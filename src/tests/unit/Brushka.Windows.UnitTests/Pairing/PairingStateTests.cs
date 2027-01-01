using Brushka.Windows.Application.Broadcasting;
using Brushka.Windows.Application.Pairing;
using Brushka.Windows.Contracts.Pairing;

namespace Brushka.Windows.UnitTests.Pairing;

public sealed class PairingStateTests
{
    private static readonly PairingStatus?[] _notStopped =
    [
        null,
        new PairingPreparing(),
        Code("BCDF-GHJK"),
        new PairingUnavailable(),
        new PairingConnected("Test family"),
    ];

    private PairingState _state = null!;

    [SetUp]
    public void SetUp() => _state = new PairingState(new LatestValueBroadcaster<PairingStatus>());

    [Test]
    public void Current_IsNull_WhenNothingWasReported() => _state.Current.ShouldBeNull();

    [Test]
    public async Task Watch_StartsWithCurrent_WhenStatusExists()
    {
        // Arrange
        _state.Report(Code("BCDF-GHJK"));
        await using var statuses = Subscribe();

        // Act
        var first = await Next(statuses);

        // Assert
        first.ShouldBe(Code("BCDF-GHJK"));
    }

    [Test]
    public async Task Watch_WaitsForFirstStatus_WhenNothingWasReported()
    {
        // Arrange
        await using var statuses = Subscribe();
        var pending = Next(statuses);
        var wasPending = !pending.IsCompleted;

        // Act
        _state.Report(new PairingPreparing());

        // Assert
        wasPending.ShouldBeTrue();
        var first = await pending;
        first.ShouldBe(new PairingPreparing());
    }

    [Test]
    public async Task Watch_ReturnsLatest_WhenConsumerIsSlow()
    {
        // Arrange
        _state.Report(new PairingPreparing());
        await using var statuses = Subscribe();
        await Next(statuses);

        // Act
        _state.Report(Code("BCDF-GHJK"));
        _state.Report(new PairingUnavailable());
        _state.Report(Code("LMNP-QRST"));

        // Assert
        var next = await Next(statuses);
        next.ShouldBe(Code("LMNP-QRST"));
    }

    [Test]
    public async Task Watch_ReturnsChangesToAll_WhenTwoConsumersWatch()
    {
        // Arrange
        _state.Report(new PairingPreparing());
        await using var first = Subscribe();
        await using var second = Subscribe();
        await Next(first);
        await Next(second);

        // Act
        _state.Report(new PairingStopped());

        // Assert
        var firstNext = await Next(first);
        var secondNext = await Next(second);
        firstNext.ShouldBe(new PairingStopped());
        secondNext.ShouldBe(new PairingStopped());
    }

    [Test]
    public async Task Report_PublishesNothing_WhenStatusIsEqual()
    {
        // Arrange
        _state.Report(Code("BCDF-GHJK"));
        await using var statuses = Subscribe();
        await Next(statuses);
        var pending = Next(statuses);

        // Act
        _state.Report(Code("BCDF-GHJK"));
        var wasPending = !pending.IsCompleted;
        _state.Report(new PairingUnavailable());
        var next = await pending;

        // Assert
        wasPending.ShouldBeTrue();
        next.ShouldBe(new PairingUnavailable());
    }

    [Test]
    public void TryReport_Reports_WhenStatusIsUnchanged()
    {
        // Arrange
        var connected = new PairingConnected(null);
        _state.Report(connected);

        // Act
        var reported = _state.TryReport(connected, new PairingConnected("Test family"));

        // Assert
        reported.ShouldBeTrue();
        _state.Current.ShouldBe(new PairingConnected("Test family"));
    }

    [Test]
    public void TryReport_ChangesNothing_WhenPairingWasReset()
    {
        // Arrange
        var connected = new PairingConnected(null);
        _state.Report(connected);
        _state.Report(new PairingPreparing());

        // Act
        var reported = _state.TryReport(connected, new PairingConnected("Test family"));

        // Assert
        reported.ShouldBeFalse();
        _state.Current.ShouldBe(new PairingPreparing());
    }

    [Test]
    public void TryReport_ChangesNothing_WhenPairedAgainWithEqualStatus()
    {
        // Arrange
        var connected = new PairingConnected(null);
        _state.Report(connected);
        _state.Report(new PairingPreparing());
        _state.Report(new PairingConnected(null));

        // Act
        var reported = _state.TryReport(connected, new PairingConnected("Test family"));

        // Assert
        reported.ShouldBeFalse();
        _state.Current.ShouldBe(new PairingConnected(null));
    }

    [Test]
    public void TryReport_Reports_WhenNothingWasReportedAndNullIsExpected()
    {
        // Act
        var reported = _state.TryReport(null, new PairingConnected(null));

        // Assert
        reported.ShouldBeTrue();
        _state.Current.ShouldBe(new PairingConnected(null));
    }

    [Test]
    public void RequestStart_ReportsPreparing_WhenStopped()
    {
        // Arrange
        _state.Report(new PairingStopped());

        // Act
        _state.RequestStart();

        // Assert
        _state.Current.ShouldBe(new PairingPreparing());
    }

    [TestCaseSource(nameof(_notStopped))]
    public void RequestStart_ChangesNothing_WhenNotStopped(PairingStatus? status)
    {
        // Arrange
        if (status is not null)
            _state.Report(status);

        // Act
        _state.RequestStart();

        // Assert
        _state.Current.ShouldBeSameAs(status);
    }

    private static CancellationToken Token => TestContext.CurrentContext.CancellationToken;

    private static PairingCode Code(string userCode) =>
        new(userCode, $"https://panel.example/devices/add?code={userCode}");

    private static async Task<PairingStatus> Next(IAsyncEnumerator<PairingStatus> statuses)
    {
        var moved = await statuses.MoveNextAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(5), Token);
        moved.ShouldBeTrue();
        return statuses.Current;
    }

    private IAsyncEnumerator<PairingStatus> Subscribe() => _state.Watch(Token).GetAsyncEnumerator(Token);
}
