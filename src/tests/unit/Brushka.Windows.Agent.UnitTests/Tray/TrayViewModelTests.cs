using Brushka.Windows.Agent.About;
using Brushka.Windows.Agent.Connection;
using Brushka.Windows.Agent.Pairing;
using Brushka.Windows.Agent.Reset;
using Brushka.Windows.Agent.State;
using Brushka.Windows.Agent.Tray;
using Brushka.Windows.Contracts.Pairing;

namespace Brushka.Windows.Agent.UnitTests.Tray;

[SetUICulture("en-US")]
public sealed class TrayViewModelTests
{
    private const string TimeLeft = "Brushka: 20 min left";
    private const string NotSetUp = "Brushka: this PC is not set up yet";
    private const string Connect = "Connect this PC";

    private static readonly TestCaseData[] _rows =
    [
        new(null, TimeLeft, null),
        new(new PairingPreparing(), NotSetUp, Connect),
        new(new PairingCode("BCDF-GHJK", "https://panel.example/x"), NotSetUp, Connect),
        new(new PairingUnavailable(), NotSetUp, Connect),
        new(new PairingStopped(), NotSetUp, Connect),
        new(new PairingConnected("Smith"), TimeLeft, "Connect this PC again"),
    ];

    private AgentState _state = null!;
    private IAboutPresenter _about = null!;
    private IPairingPresenter _pairing = null!;
    private IServiceLink _link = null!;
    private IResetLauncher _reset = null!;
    private TrayViewModel _viewModel = null!;
    private List<string?> _changed = null!;

    [SetUp]
    public void SetUp()
    {
        _state = new AgentState();
        _about = Substitute.For<IAboutPresenter>();
        _pairing = Substitute.For<IPairingPresenter>();
        _link = Substitute.For<IServiceLink>();
        _reset = Substitute.For<IResetLauncher>();
        _viewModel = new TrayViewModel(_state, _about, _pairing, _link, _reset);
        _changed = [];
        _viewModel.PropertyChanged += (_, change) => _changed.Add(change.PropertyName);
    }

    [Test]
    public void IsShown_IsFalse_WhenNeverConnected()
    {
        // Act
        var shown = _viewModel.IsShown;

        // Assert
        shown.ShouldBeFalse();
    }

    [Test]
    public void Tooltip_ShowsTimeLeft_WhenStateChanges()
    {
        // Act
        _state.Update(new AgentStatus(IsConnected: true, MinutesLeft: 20));

        // Assert
        _viewModel.Tooltip.ShouldBe("Brushka: 20 min left");
        _viewModel.IsShown.ShouldBeTrue();
        _changed.ShouldContain(nameof(TrayViewModel.Tooltip));
    }

    [Test]
    public void IsShown_RaisesPropertyChanged_WhenFirstConnected()
    {
        // Act
        _state.Update(new AgentStatus(IsConnected: true, MinutesLeft: null));

        // Assert
        _changed.ShouldContain(nameof(TrayViewModel.IsShown));
    }

    [Test]
    public void Tooltip_ShowsOnlyProductName_WhenConnectionIsLost()
    {
        // Arrange
        _state.Update(new AgentStatus(IsConnected: true, MinutesLeft: 20));

        // Act
        _state.Update(new AgentStatus(IsConnected: false, MinutesLeft: null));

        // Assert
        _viewModel.Tooltip.ShouldBe("Brushka");
        _viewModel.IsShown.ShouldBeTrue();
    }

    [TestCaseSource(nameof(_rows))]
    public void Tooltip_MatchesStatus_WhenPairingArrives(PairingStatus? status, string tooltip, string? item)
    {
        // Act
        Report(status);

        // Assert
        _viewModel.Tooltip.ShouldBe(tooltip);
        _viewModel.PairingText.ShouldBe(item);
    }

    [Test]
    public void PairingText_RaisesPropertyChanged_WhenStatusChanges()
    {
        // Act
        Report(new PairingPreparing());

        // Assert
        _changed.ShouldContain(nameof(TrayViewModel.PairingText));
    }

    [Test]
    public async Task Pair_ShowsWindow_WhenPreparing()
    {
        // Arrange
        Report(new PairingPreparing());

        // Act
        await _viewModel.Pair();

        // Assert
        _pairing.Received(1).Show();
        _link.DidNotReceive().StartPairing();
        await _reset.DidNotReceive().Start();
    }

    [Test]
    public async Task Pair_StartsPairingAndShowsWindow_WhenStopped()
    {
        // Arrange
        Report(new PairingStopped());

        // Act
        await _viewModel.Pair();

        // Assert
        _link.Received(1).StartPairing();
        _pairing.Received(1).Show();
    }

    [Test]
    public async Task Pair_StartsReset_WhenConnected()
    {
        // Arrange
        Report(new PairingConnected("Smith"));

        // Act
        await _viewModel.Pair();

        // Assert
        await _reset.Received(1).Start();
        _pairing.DidNotReceive().Show();
        _link.DidNotReceive().StartPairing();
    }

    // The menu can still be open when the connection is lost.
    [Test]
    public async Task Pair_DoesNothing_WhenStatusIsUnknown()
    {
        // Act
        await _viewModel.Pair();

        // Assert
        _pairing.DidNotReceive().Show();
        await _reset.DidNotReceive().Start();
    }

    [Test]
    public void OpenAbout_ShowsAboutWindow_WhenChosen()
    {
        // Act
        _viewModel.OpenAbout();

        // Assert
        _about.Received(1).Show();
    }

    private void Report(PairingStatus? status) =>
        _state.Update(new AgentStatus(IsConnected: true, MinutesLeft: 20, status));
}
