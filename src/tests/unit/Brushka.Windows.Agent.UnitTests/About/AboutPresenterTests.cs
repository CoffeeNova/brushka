using Brushka.Windows.Agent.About;

namespace Brushka.Windows.Agent.UnitTests.About;

public sealed class AboutPresenterTests
{
    private FakeWindows _windows = null!;
    private AboutPresenter _presenter = null!;

    [SetUp]
    public void SetUp()
    {
        _windows = new FakeWindows();
        _presenter = new AboutPresenter(_windows);
    }

    [Test]
    public void Show_BringsOpenWindowToFront_WhenShownTwice()
    {
        // Arrange
        _presenter.Show();

        // Act
        _presenter.Show();

        // Assert
        var window = _windows.Created.ShouldHaveSingleItem();
        window.Shown.ShouldBe(1);
        window.Activated.ShouldBe(1);
    }

    [Test]
    public void Show_OpensNewWindow_WhenEarlierOneWasClosed()
    {
        // Arrange
        _presenter.Show();
        _windows.Created[0].Close();

        // Act
        _presenter.Show();

        // Assert
        _windows.Created.Count.ShouldBe(2);
        _windows.Created[1].Shown.ShouldBe(1);
    }

    private sealed class FakeWindows : IAboutWindowFactory
    {
        public List<FakeWindow> Created { get; } = [];

        public IAboutWindow Create()
        {
            var window = new FakeWindow();
            Created.Add(window);
            return window;
        }
    }

    private sealed class FakeWindow : IAboutWindow
    {
        public event EventHandler? Closed;

        public int Shown { get; private set; }

        public int Activated { get; private set; }

        public void Show() => Shown++;

        public void Activate() => Activated++;

        public void Close() => Closed?.Invoke(this, EventArgs.Empty);
    }
}
