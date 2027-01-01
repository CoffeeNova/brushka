using Brushka.Windows.Agent.About;
using Brushka.Windows.Agent.Windowing;

namespace Brushka.Windows.Agent.UnitTests.About;

public sealed class AboutPresenterTests
{
    private IAboutWindow _window = null!;
    private IAboutWindowFactory _windows = null!;
    private AboutPresenter _presenter = null!;

    [SetUp]
    public void SetUp()
    {
        _window = Substitute.For<IAboutWindow>();
        _windows = Substitute.For<IAboutWindowFactory>();
        _windows.Create().Returns(_window);
        _presenter = new AboutPresenter(_windows, new SingleWindow<IAboutWindow>());
    }

    [Test]
    public void Show_BringsOpenWindowToFront_WhenShownTwice()
    {
        // Arrange
        _presenter.Show();

        // Act
        _presenter.Show();

        // Assert
        _windows.Received(1).Create();
        _window.Received(1).Show();
        _window.Received(1).Activate();
    }

    [Test]
    public void Show_OpensNewWindow_WhenEarlierOneWasClosed()
    {
        // Arrange
        var second = Substitute.For<IAboutWindow>();
        _windows.Create().Returns(_window, second);
        _presenter.Show();
        _window.Closed += Raise.Event();

        // Act
        _presenter.Show();

        // Assert
        _window.Received(1).Show();
        second.Received(1).Show();
    }
}
