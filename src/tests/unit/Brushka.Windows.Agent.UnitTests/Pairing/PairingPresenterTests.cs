using Brushka.Windows.Agent.Pairing;
using Brushka.Windows.Agent.State;
using Brushka.Windows.Contracts.Pairing;

namespace Brushka.Windows.Agent.UnitTests.Pairing;

public sealed class PairingPresenterTests
{
    private static readonly PairingStatus[] _opening =
    [
        new PairingPreparing(),
        Code("BCDF-GHJK"),
        new PairingUnavailable(),
    ];

    private static readonly PairingStatus[] _silent = [new PairingStopped(), new PairingConnected(null)];

    private AgentState _state = null!;
    private IPairingWindowFactory _windows = null!;
    private List<IPairingWindow> _opened = null!;
    private ShownCode _shown = null!;
    private PairingPresenter _presenter = null!;

    [SetUp]
    public void SetUp()
    {
        _state = new AgentState();
        _opened = [];
        _windows = Substitute.For<IPairingWindowFactory>();
        _windows.Create().Returns(_ => Open());
        _shown = new ShownCode();
        _presenter = new PairingPresenter(_state, _windows, _shown);
        _presenter.Start();
    }

    [TestCaseSource(nameof(_opening))]
    public void Start_OpensWindow_WhenFirstStatusNeedsPairing(PairingStatus status)
    {
        // Act
        Report(status);

        // Assert
        _opened.ShouldHaveSingleItem().Received(1).Show();
    }

    [TestCaseSource(nameof(_silent))]
    public void Start_DoesNotOpen_WhenFirstStatusNeedsNoPairing(PairingStatus status)
    {
        // Act
        Report(status);

        // Assert
        _opened.ShouldBeEmpty();
    }

    [Test]
    public void Start_OpensWindow_WhenConnectedChangesToPreparing()
    {
        // Arrange
        Report(new PairingConnected("Smith"));

        // Act
        Report(new PairingPreparing());

        // Assert
        _opened.ShouldHaveSingleItem();
    }

    [Test]
    public void Start_DoesNotOpen_WhenStoppedChangesToPreparing()
    {
        // Arrange
        Report(new PairingStopped());

        // Act
        Report(new PairingPreparing());

        // Assert
        _opened.ShouldBeEmpty();
    }

    [Test]
    public void Start_DoesNotReopen_WhenUserClosedWindow()
    {
        // Arrange
        Report(Code("BCDF-GHJK"));
        Close(_opened[0]);

        // Act
        Report(Code("LMNP-QRST"));
        Report(null);
        Report(Code("LMNP-QRST"));

        // Assert
        _opened.ShouldHaveSingleItem();
    }

    [Test]
    public void Start_ClearsShownCode_WhenConnectedWhileWindowIsClosed()
    {
        // Arrange
        Report(Code("BCDF-GHJK"));
        _shown.Last = "BCDF-GHJK";
        Close(_opened[0]);

        // Act
        Report(new PairingConnected("Smith"));

        // Assert
        _shown.Last.ShouldBeNull();
    }

    [Test]
    public void Start_OpensOnce_WhenStatusChanges()
    {
        // Act
        Report(new PairingPreparing());
        Report(Code("BCDF-GHJK"));
        Report(new PairingUnavailable());

        // Assert
        _opened.ShouldHaveSingleItem().Received(1).Show();
    }

    [Test]
    public void Show_ActivatesWindow_WhenAlreadyOpen()
    {
        // Arrange
        _presenter.Show();

        // Act
        _presenter.Show();

        // Assert
        var window = _opened.ShouldHaveSingleItem();
        window.Received(1).Show();
        window.Received(1).Activate();
    }

    [Test]
    public void Show_OpensNewWindow_WhenEarlierOneWasClosed()
    {
        // Arrange
        _presenter.Show();
        Close(_opened[0]);

        // Act
        _presenter.Show();

        // Assert
        _opened.Count.ShouldBe(2);
        _opened[0].ViewModel.Received(1).Dispose();
        _opened[1].ViewModel.DidNotReceive().Dispose();
    }

    private static PairingCode Code(string userCode) =>
        new(userCode, $"https://panel.example/devices/add?code={userCode}");

    private static void Close(IPairingWindow window) => window.Closed += Raise.Event();

    private IPairingWindow Open()
    {
        var window = Substitute.For<IPairingWindow>();
        window.ViewModel.Returns(Substitute.For<IPairingViewModel>());
        _opened.Add(window);
        return window;
    }

    private void Report(PairingStatus? status) =>
        _state.Update(new AgentStatus(IsConnected: status is not null, MinutesLeft: null, status));
}
