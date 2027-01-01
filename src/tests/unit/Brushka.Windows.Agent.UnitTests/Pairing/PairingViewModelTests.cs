using Brushka.Windows.Agent.Browsing;
using Brushka.Windows.Agent.Connection;
using Brushka.Windows.Agent.Pairing;
using Brushka.Windows.Agent.State;
using Brushka.Windows.Contracts.Pairing;

namespace Brushka.Windows.Agent.UnitTests.Pairing;

[SetUICulture("en-US")]
public sealed class PairingViewModelTests
{
    private const string FirstCode = "BCDF-GHJK";
    private const string SecondCode = "LMNP-QRST";
    private const string Updated = "The code was updated.";

    private static readonly TestCaseData[] _withoutCode =
    [
        new(null, "No connection", "Trying again. Check the internet connection of this PC.", null),
        new(new PairingPreparing(), "Preparing the code", "This takes a few seconds.", null),
        new(new PairingUnavailable(), "No connection", "Trying again. Check the internet connection of this PC.", null),
        new(
            new PairingStopped(),
            "The code is no longer shown",
            "This PC was not connected within 24 hours.",
            "Get a new code"
        ),
        new(
            new PairingConnected("Smith"),
            "This PC is connected",
            "Now choose in the web panel which Windows account belongs to which child. Limits work only after that.",
            null
        ),
    ];

    private AgentState _state = null!;
    private IServiceLink _link = null!;
    private IBrowser _browser = null!;
    private ShownCode _shown = null!;
    private PairingViewModel _viewModel = null!;
    private int _changes;

    [SetUp]
    public void SetUp()
    {
        _state = new AgentState();
        _link = Substitute.For<IServiceLink>();
        _browser = Substitute.For<IBrowser>();
        _shown = new ShownCode();
        _viewModel = Open();
        _changes = 0;
        _viewModel.PropertyChanged += (_, _) => _changes++;
    }

    [TearDown]
    public void TearDown() => _viewModel.Dispose();

    [TestCaseSource(nameof(_withoutCode))]
    public void Heading_MatchesStatus_WhenNoCodeIsShown(
        PairingStatus? status,
        string heading,
        string text,
        string? action
    )
    {
        // Act
        Report(status);

        // Assert
        _viewModel.Heading.ShouldBe(heading);
        _viewModel.Text.ShouldBe(text);
        _viewModel.ActionText.ShouldBe(action);
        _viewModel.Code.ShouldBeNull();
        _viewModel.Qr.ShouldBeNull();
        _viewModel.UpdatedNote.ShouldBeNull();
        _changes.ShouldBe(1);
    }

    [Test]
    public void Heading_MatchesStatus_WhenCodeIsShown()
    {
        // Act
        Report(PairingCodes.Create(FirstCode));

        // Assert
        _viewModel.Title.ShouldBe("Connect this PC");
        _viewModel.Heading.ShouldBe("Connect this PC to your family");
        _viewModel.Text.ShouldStartWith("Scan the QR code with your phone, or open the page on this PC.");
        _viewModel.Code.ShouldBe(FirstCode);
        _viewModel.Qr.ShouldNotBeNull();
        _viewModel.QrName.ShouldBe("QR code with the link to connect this PC");
        _viewModel.ActionText.ShouldBe("Open in browser");
        _viewModel.FamilyText.ShouldBeNull();
    }

    [Test]
    public void Code_IsShown_WhenStatusArrivedBeforeWindow()
    {
        // Arrange
        Report(PairingCodes.Create(FirstCode));

        // Act
        using var later = Open();

        // Assert
        later.Code.ShouldBe(FirstCode);
    }

    [Test]
    public async Task Act_OpensExactLink_WhenCodeIsShown()
    {
        // Arrange
        var code = PairingCodes.Create(FirstCode);
        Report(code);

        // Act
        await _viewModel.Act();

        // Assert
        await _browser.Received(1).Open(Arg.Is<Uri>(address => address.AbsoluteUri == code.Link));
        _link.DidNotReceive().StartPairing();
    }

    [Test]
    public async Task Act_StartsPairing_WhenStopped()
    {
        // Arrange
        Report(new PairingStopped());

        // Act
        await _viewModel.Act();

        // Assert
        _link.Received(1).StartPairing();
        await _browser.DidNotReceiveWithAnyArgs().Open(default!);
    }

    [Test]
    public void UpdatedNote_IsNull_WhenCodeIsFirst()
    {
        // Act
        Report(PairingCodes.Create(FirstCode));

        // Assert
        _viewModel.UpdatedNote.ShouldBeNull();
    }

    [Test]
    public void UpdatedNote_IsShown_WhenCodeChanges()
    {
        // Arrange
        Report(PairingCodes.Create(FirstCode));

        // Act
        Report(PairingCodes.Create(SecondCode));

        // Assert
        _viewModel.UpdatedNote.ShouldBe(Updated);
    }

    [Test]
    public void UpdatedNote_StaysAsItWas_WhenSameCodeArrivesAgain()
    {
        // Arrange
        Report(PairingCodes.Create(FirstCode));
        Report(PairingCodes.Create(SecondCode));
        Report(null);

        // Act
        Report(PairingCodes.Create(SecondCode));

        // Assert
        _viewModel.UpdatedNote.ShouldBe(Updated);
    }

    [Test]
    public void UpdatedNote_IsNull_WhenWindowOpensAgainWithSameCode()
    {
        // Arrange
        Report(PairingCodes.Create(FirstCode));
        Report(PairingCodes.Create(SecondCode));
        _viewModel.Dispose();

        // Act
        using var later = Open();

        // Assert
        later.UpdatedNote.ShouldBeNull();
    }

    // The presenter clears the shown code when the PC is connected.
    [Test]
    public void UpdatedNote_IsNull_WhenFirstCodeComesAfterReset()
    {
        // Arrange
        Report(PairingCodes.Create(FirstCode));
        Report(PairingCodes.Create(SecondCode));
        Report(new PairingConnected("Smith"));
        _shown.Last = null;
        Report(new PairingPreparing());

        // Act
        Report(PairingCodes.Create(FirstCode));

        // Assert
        _viewModel.UpdatedNote.ShouldBeNull();
    }

    [Test]
    public void FamilyText_IsNull_WhenNameIsUnknown()
    {
        // Act
        Report(new PairingConnected(null));

        // Assert
        _viewModel.FamilyText.ShouldBeNull();
    }

    [Test]
    public void FamilyText_Appears_WhenNameArrivesLater()
    {
        // Arrange
        Report(new PairingConnected(null));

        // Act
        Report(new PairingConnected("Smith {0}"));

        // Assert
        _viewModel.FamilyText.ShouldBe("Family: Smith {0}");
    }

    [Test]
    public void Dispose_StopsUpdates_WhenWindowIsClosed()
    {
        // Act
        _viewModel.Dispose();
        Report(PairingCodes.Create(FirstCode));

        // Assert
        _changes.ShouldBe(0);
        _shown.Last.ShouldBeNull();
    }

    private PairingViewModel Open() => new(_state, _link, _browser, _shown);

    private void Report(PairingStatus? status) =>
        _state.Update(new AgentStatus(IsConnected: status is not null, MinutesLeft: null, status));
}
