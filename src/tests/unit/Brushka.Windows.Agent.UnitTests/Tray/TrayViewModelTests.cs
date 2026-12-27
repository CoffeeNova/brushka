using Brushka.Windows.Agent.About;
using Brushka.Windows.Agent.State;
using Brushka.Windows.Agent.Tray;

namespace Brushka.Windows.Agent.UnitTests.Tray;

[SetUICulture("en-US")]
public sealed class TrayViewModelTests
{
    private AgentState _state = null!;
    private IAboutPresenter _about = null!;
    private TrayViewModel _viewModel = null!;
    private List<string?> _changed = null!;

    [SetUp]
    public void SetUp()
    {
        _state = new AgentState();
        _about = Substitute.For<IAboutPresenter>();
        _viewModel = new TrayViewModel(_state, _about);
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

    [Test]
    public void OpenAbout_ShowsAboutWindow_WhenChosen()
    {
        // Act
        _viewModel.OpenAbout();

        // Assert
        _about.Received(1).Show();
    }
}
