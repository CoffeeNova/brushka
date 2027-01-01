#if DEBUG
using Brushka.Windows.Application.Broadcasting;
using Brushka.Windows.Application.Pairing;
using Brushka.Windows.Contracts.Pairing;
using Brushka.Windows.Service.Hosting;
using Brushka.Windows.UnitTests.Agents;
using Microsoft.Extensions.Options;

namespace Brushka.Windows.IntegrationTests.Hosting;

public sealed class DevelopmentPairingTests
{
    private static readonly TimeSpan _step = TimeSpan.FromSeconds(20);
    private static readonly PairingStatus[] _untilStopped =
    [
        Code("BCDF-GHJK"),
        Code("LMNP-QRST"),
        new PairingUnavailable(),
        Code("VWXZ-BCDF"),
        new PairingStopped(),
    ];

    private PairingState _pairing = null!;
    private RecordingTimeProvider _time = null!;
    private DevelopmentPairing _service = null!;

    [SetUp]
    public async Task SetUp()
    {
        _pairing = new PairingState(new LatestValueBroadcaster<PairingStatus>());
        _time = new RecordingTimeProvider();
        var options = new PairingOptions { ConfirmationPage = "http://localhost:5090/devices/add" };
        _service = new DevelopmentPairing(_pairing, new ConfirmationLinks(Options.Create(options)), _time);
        await _service.StartAsync(Token);
    }

    [TearDown]
    public async Task TearDown()
    {
        await _service.StopAsync(CancellationToken.None);
        _service.Dispose();
    }

    [Test]
    public async Task ExecuteAsync_ReportsStatesInOrder_WhenTimePasses()
    {
        // Act and Assert
        await WaitFor(new PairingPreparing());
        await AssertSteps(_untilStopped);
    }

    [Test]
    public async Task ExecuteAsync_Continues_WhenStartIsRequested()
    {
        // Arrange
        await AssertSteps(_untilStopped);

        // Act
        _pairing.RequestStart();

        // Assert
        await AssertSteps(Code("GHJK-LMNP"), new PairingConnected(null), new PairingConnected("Test family"));
    }

    [Test]
    public async Task ExecuteAsync_StartsOver_WhenPairingIsReset()
    {
        // Arrange
        await GoToConnected();
        await AssertSteps(new PairingConnected("Test family"));

        // Act
        _pairing.Report(new PairingPreparing());

        // Assert
        await AssertSteps(_untilStopped);
    }

    [Test]
    public async Task ExecuteAsync_DoesNotReportFamily_WhenPairingIsResetBeforeNameArrives()
    {
        // Arrange
        await GoToConnected();
        await _time.WaitForDelay(Token);
        _time.Advance(_step / 2);

        // Act
        _pairing.Report(new PairingPreparing());
        _time.Advance(_step / 2);
        var next = await _time.WaitForDelay(Token);
        var afterNameDelay = _pairing.Current;
        _time.Advance(next);
        await WaitFor(Code("BCDF-GHJK"));

        // Assert
        afterNameDelay.ShouldBe(new PairingPreparing());
    }

    private static CancellationToken Token => TestContext.CurrentContext.CancellationToken;

    private static PairingCode Code(string userCode) =>
        new(userCode, $"http://localhost:5090/devices/add?code={userCode}");

    private async Task GoToConnected()
    {
        await AssertSteps(_untilStopped);
        _pairing.RequestStart();
        await AssertSteps(Code("GHJK-LMNP"), new PairingConnected(null));
    }

    private async Task AssertSteps(params PairingStatus[] statuses)
    {
        foreach (var status in statuses)
        {
            var delay = await _time.WaitForDelay(Token);
            delay.ShouldBe(_step);
            _time.Advance(delay);
            await WaitFor(status);
        }
    }

    private async Task WaitFor(PairingStatus status)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(Token);
        limit.CancelAfter(TimeSpan.FromSeconds(5));
        while (_pairing.Current != status)
            await Task.Delay(TimeSpan.FromMilliseconds(5), limit.Token);
    }
}
#endif
