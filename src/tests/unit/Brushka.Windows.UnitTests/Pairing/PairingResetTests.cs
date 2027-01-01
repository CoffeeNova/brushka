using Brushka.Windows.Application.Accounting;
using Brushka.Windows.Application.Broadcasting;
using Brushka.Windows.Application.Data;
using Brushka.Windows.Application.Pairing;
using Brushka.Windows.Application.Pairing.DeleteFamilyData;
using Brushka.Windows.Application.Time;
using Brushka.Windows.Contracts.Pairing;
using Brushka.Windows.UnitTests.Support;
using Brushka.Windows.UnitTests.Time;
using Mediator;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Time.Testing;
using NSubstitute.Core;

namespace Brushka.Windows.UnitTests.Pairing;

public sealed class PairingResetTests
{
    private const string Zone = "Europe/Berlin";

    private static readonly PairingConnected _connected = new("Smith");

    private ISender _sender = null!;
    private ILocalDatabaseGuard _database = null!;
    private ServiceProvider _provider = null!;
    private AccountingGate _gate = null!;
    private ServiceClock _clock = null!;
    private PairingState _pairing = null!;
    private FakeLogger<PairingReset> _logger = null!;
    private PairingReset _reset = null!;

    [SetUp]
    public void SetUp()
    {
        _sender = Substitute.For<ISender>();
        _provider = new ServiceCollection().AddScoped(_ => _sender).BuildServiceProvider();
        _database = Substitute.For<ILocalDatabaseGuard>();
        _database.Run(default!, default).ReturnsForAnyArgs(Run);
        _gate = new AccountingGate();
        _clock = new ServiceClock(new FakeTimeProvider(), new FakeUptimeClock(), new FakeLogger<ServiceClock>());
        _clock.Synchronize(DateTimeOffset.UnixEpoch, Zone);
        _pairing = new PairingState(new LatestValueBroadcaster<PairingStatus>());
        _pairing.Report(_connected);
        _logger = new FakeLogger<PairingReset>();
        _reset = new PairingReset(
            _provider.GetRequiredService<IServiceScopeFactory>(),
            _database,
            _gate,
            _clock,
            _pairing,
            _logger
        );
    }

    [TearDown]
    public void TearDown()
    {
        _gate.Dispose();
        _provider.Dispose();
    }

    [Test]
    public async Task Reset_ReportsPreparing_WhenSaved()
    {
        // Act
        var result = await _reset.Reset(Token);

        // Assert
        result.Value.ShouldBe(new PairingWasReset());
        _pairing.Current.ShouldBe(new PairingPreparing());
        _clock.Read().TimeZoneId.ShouldBeNull();
        await _sender.Received(1).Send(new DeleteFamilyDataCommand(), Token);
    }

    [Test]
    public async Task Reset_KeepsStatusAndTimeZone_WhenSavingFails()
    {
        // Arrange
        RefuseSaving();

        // Act
        var result = await _reset.Reset(Token);

        // Assert
        result.Value.ShouldBe(new LocalDatabaseError(13));
        _pairing.Current.ShouldBeSameAs(_connected);
        _clock.Read().TimeZoneId.ShouldBe(Zone);
        var record = _logger.Collector.GetSnapshot().ShouldHaveSingleItem();
        record.Level.ShouldBe(LogLevel.Warning);
        record.GetStructuredStateValue("SqliteErrorCode").ShouldBe("13");
    }

    [Test]
    public async Task Reset_Waits_WhenAccountingStepRuns()
    {
        // Arrange
        var step = await _gate.Enter(Token);

        // Act
        var reset = _reset.Reset(Token);
        var wasPending = !reset.IsCompleted;
        var callsWhileHeld = _database.ReceivedCalls().Count();
        step.Dispose();
        await reset.WaitAsync(TimeSpan.FromSeconds(5), Token);

        // Assert
        wasPending.ShouldBeTrue();
        callsWhileHeld.ShouldBe(0);
        _pairing.Current.ShouldBe(new PairingPreparing());
    }

    [Test]
    public async Task Reset_ReleasesGate_WhenSavingFails()
    {
        // Arrange
        RefuseSaving();

        // Act
        await _reset.Reset(Token);

        // Assert
        using var step = await _gate.Enter(Token).WaitAsync(TimeSpan.FromSeconds(5), Token);
    }

    [Test]
    public async Task Reset_LogsNoPersonalData_WhenSaved()
    {
        // Act
        await _reset.Reset(Token);

        // Assert
        var record = _logger.Collector.GetSnapshot().ShouldHaveSingleItem();
        record.Message.ShouldBe("The pairing of this PC was reset.");
        string[] secrets = ["Smith", Zone, "S-1-"];
        LogTexts
            .Of(record)
            .ShouldAllBe(text => !secrets.Any(secret => text.Contains(secret, StringComparison.Ordinal)));
    }

    private static CancellationToken Token => TestContext.CurrentContext.CancellationToken;

    private static async Task<LocalDatabaseResult> Run(CallInfo call)
    {
        var rows = await call.Arg<Func<CancellationToken, Task<int>>>()(call.Arg<CancellationToken>());
        return new ChangesSaved(rows);
    }

    private void RefuseSaving() => _database.Run(default!, default).ReturnsForAnyArgs(new LocalDatabaseError(13));
}
