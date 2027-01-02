using Avalonia;
using Brushka.Windows.Agent.Connection;
using Brushka.Windows.Agent.Overlay;
using Brushka.Windows.Agent.State;
using Brushka.Windows.Agent.Threading;
using Microsoft.Extensions.Time.Testing;

namespace Brushka.Windows.Agent.UnitTests.Overlay;

public sealed class OverlayPresenterTests
{
    private static readonly TimeSpan _second = TimeSpan.FromSeconds(1);
    private static readonly MonitorArea _primary = new(new PixelRect(0, 0, 1920, 1080), IsPrimary: true);
    private static readonly MonitorArea _left = new(new PixelRect(-1280, 0, 1280, 1024), IsPrimary: false);
    private static readonly MonitorArea _right = new(new PixelRect(1920, 0, 2560, 1440), IsPrimary: false);

    private AgentState _state = null!;
    private IServiceLink _link = null!;
    private IMonitors _monitors = null!;
    private IOverlayWindowFactory _windows = null!;
    private IForeground _foreground = null!;
    private FakeTimeProvider _time = null!;
    private List<OpenedWindow> _opened = null!;
    private Queue<Action>? _held;

    [SetUp]
    public void SetUp()
    {
        _state = new AgentState();
        _link = Substitute.For<IServiceLink>();
        _monitors = Substitute.For<IMonitors>();
        _opened = [];
        _windows = Substitute.For<IOverlayWindowFactory>();
        _windows.CreateWithContent(default!, default!).ReturnsForAnyArgs(Open);
        _windows.CreateBackground(default!, default!).ReturnsForAnyArgs(Open);
        _foreground = Substitute.For<IForeground>();
        _time = new FakeTimeProvider();
        _held = null;
        var dispatcher = Substitute.For<IUiDispatcher>();
        dispatcher.WhenForAnyArgs(ui => ui.Post(default!)).Do(call => Post(call.Arg<Action>()));
        SetMonitors(_primary, _left);
        new OverlayPresenter(_state, _link, _monitors, _windows, _foreground, dispatcher, _time).Start();
    }

    [Test]
    public void Start_OpensWindowPerMonitor_WhenOverlayIsShown()
    {
        // Act
        Show();

        // Assert
        _opened.Select(opened => opened.Monitor).ShouldBe([_primary, _left], ignoreOrder: true);
        foreach (var opened in _opened)
            opened.Window.Received(1).Show();
    }

    [Test]
    public void Start_PutsContentOnlyOnPrimary_WhenThereAreTwoMonitors()
    {
        // Act
        Show();

        // Assert
        _windows.ReceivedWithAnyArgs(1).CreateWithContent(default!, default!);
        _windows.Received(1).CreateWithContent(_primary, Arg.Any<Action>());
        _windows.ReceivedWithAnyArgs(1).CreateBackground(default!, default!);
        _windows.Received(1).CreateBackground(_left, Arg.Any<Action>());
    }

    [Test]
    public void Start_OpensNothingNew_WhenShownIsRepeated()
    {
        // Arrange
        Show();

        // Act
        Show();

        // Assert
        _opened.Count.ShouldBe(2);
        AssertReleased();
    }

    [Test]
    public void Start_ReleasesWindows_WhenOverlayIsHidden()
    {
        // Arrange
        Show();

        // Act
        Hide();

        // Assert
        AssertReleased(_primary, _left);
    }

    [Test]
    public void Start_ReleasesWindows_WhenConnectionIsLost()
    {
        // Arrange
        Show();

        // Act
        Disconnect();

        // Assert
        AssertReleased(_primary, _left);
    }

    [Test]
    public void Start_OpensAndConfirmsAgain_WhenConnectionReturns()
    {
        // Arrange
        Show();
        Disconnect();
        _link.ClearReceivedCalls();

        // Act
        Show();

        // Assert
        _opened.Count.ShouldBe(4);
        _link.Received(1).ConfirmOverlay();
    }

    [Test]
    public void Start_ConfirmsAfterLastWindow_WhenOverlayIsShown()
    {
        // Act
        Show();

        // Assert
        Received.InOrder(() =>
        {
            _opened[0].Window.Show();
            _opened[1].Window.Show();
            _link.ConfirmOverlay();
        });
    }

    [Test]
    public void Start_ConfirmsAgain_WhenShownIsRepeated()
    {
        // Arrange
        Show();

        // Act
        Show();

        // Assert
        _link.Received(2).ConfirmOverlay();
    }

    [Test]
    public void Start_DoesNotConfirm_WhenOverlayIsHidden()
    {
        // Act
        Hide();

        // Assert
        _opened.ShouldBeEmpty();
        _link.DidNotReceive().ConfirmOverlay();
    }

    [Test]
    public void Start_BringsPrimaryToFront_WhenFocusIsLost()
    {
        // Arrange
        Show();
        var primary = WindowOn(_primary);
        var handle = primary.Window.Handle;
        ClearCalls();

        // Act
        primary.Deactivated();

        // Assert
        Received.InOrder(() =>
        {
            primary.Window.BringToFront();
            _foreground.Take(handle);
        });
    }

    [Test]
    public void Start_LeavesFocus_WhenOtherOverlayWindowHasForeground()
    {
        // Arrange
        Show();
        SetForeground(_left);
        ClearCalls();

        // Act
        WindowOn(_primary).Deactivated();

        // Assert
        AssertForegroundNotTaken();
    }

    [Test]
    public void Start_DoesNotTakeForeground_WhenOverlayHasIt()
    {
        // Arrange
        Show();
        SetForeground(_primary);
        ClearCalls();

        // Act
        _time.Advance(_second);

        // Assert
        AssertForegroundNotTaken();
    }

    [Test]
    public void Start_BringsEveryWindowToFront_WhenOverlayHasForeground()
    {
        // Arrange
        Show();
        SetForeground(_primary);
        ClearCalls();

        // Act
        _time.Advance(_second);

        // Assert
        WindowOn(_primary).Window.Received(1).BringToFront();
        WindowOn(_left).Window.Received(1).BringToFront();
    }

    [Test]
    public void Start_TriesAgain_WhenForegroundWasRefused()
    {
        // Arrange
        _foreground.Take(default).ReturnsForAnyArgs(new ForegroundRefusedError());
        Show();
        ClearCalls();

        // Act
        _time.Advance(_second);

        // Assert
        _foreground.ReceivedWithAnyArgs(1).Take(default);
    }

    [Test]
    public void Start_BringsPrimaryToFront_WhenSecondPassesWithoutFocus()
    {
        // Arrange
        Show();
        ClearCalls();

        // Act
        _time.Advance(_second);

        // Assert
        var primary = WindowOn(_primary).Window;
        primary.Received(1).BringToFront();
        _foreground.Received(1).Take(primary.Handle);
    }

    [Test]
    public void Start_TakesForeground_WhenOverlayOpens()
    {
        // Act
        Show();

        // Assert
        _foreground.Received(1).Take(WindowOn(_primary).Window.Handle);
    }

    [Test]
    public void Start_RestartsIgnoredTime_WhenForegroundIsTakenLater()
    {
        // Arrange
        _foreground.Take(default).ReturnsForAnyArgs(new ForegroundRefusedError());
        Show();
        _foreground.Take(default).ReturnsForAnyArgs(new ForegroundTaken());

        // Act
        _time.Advance(_second);

        // Assert
        WindowOn(_primary).Window.Received(1).RestartIgnoredTime();
    }

    [Test]
    public void Start_KeepsIgnoredTime_WhenForegroundIsRefused()
    {
        // Arrange
        _foreground.Take(default).ReturnsForAnyArgs(new ForegroundRefusedError());

        // Act
        Show();

        // Assert
        WindowOn(_primary).Window.DidNotReceive().RestartIgnoredTime();
    }

    [Test]
    public void Start_FollowsMonitors_WhenTheyChange()
    {
        // Arrange
        SetMonitors(_primary, _left, _right);
        Show();
        var resized = _left with { Bounds = new PixelRect(-1920, 0, 1920, 1080) };
        var added = new MonitorArea(new PixelRect(0, -1080, 1920, 1080), IsPrimary: false);
        SetMonitors(_primary, resized, added);

        // Act
        _time.Advance(_second);

        // Assert
        _opened.Skip(3).Select(opened => opened.Monitor).ShouldBe([resized, added], ignoreOrder: true);
        AssertReleased(_left, _right);
    }

    [Test]
    public void Start_WaitsForMonitor_WhenThereIsNone()
    {
        // Arrange
        SetMonitors();
        Show();
        var openedBefore = _opened.Count;
        var confirmedBefore = _link.ReceivedCalls().Count();
        SetMonitors(_primary);

        // Act
        _time.Advance(_second);

        // Assert
        openedBefore.ShouldBe(0);
        confirmedBefore.ShouldBe(0);
        _opened.ShouldHaveSingleItem().Monitor.ShouldBe(_primary);
        _link.Received(1).ConfirmOverlay();
    }

    [Test]
    public void Start_OpensNothing_WhenTickArrivesAfterHide()
    {
        // Arrange
        Show();
        _held = new Queue<Action>();
        _time.Advance(_second);
        Hide();
        ClearCalls();

        // Act
        var ticks = _held.Count;
        while (_held.TryDequeue(out var tick))
            tick();

        // Assert
        ticks.ShouldBe(1);
        _opened.Count.ShouldBe(2);
        AssertForegroundNotTaken();
    }

    private void Show() => Update(isConnected: true, isShown: true);

    private void Hide() => Update(isConnected: true, isShown: false);

    private void Disconnect() => Update(isConnected: false, isShown: false);

    private void Update(bool isConnected, bool isShown) =>
        _state.Update(new AgentStatus(isConnected, MinutesLeft: null, Pairing: null, isShown));

    private void SetMonitors(params MonitorArea[] monitors) => _monitors.Read().Returns(monitors);

    private void Post(Action action)
    {
        if (_held is null)
            action();
        else
            _held.Enqueue(action);
    }

    private IOverlayWindow Open(NSubstitute.Core.CallInfo call)
    {
        var window = Substitute.For<IOverlayWindow>();
        window.Handle.Returns(_opened.Count + 1);
        _opened.Add(new OpenedWindow(call.Arg<MonitorArea>(), window, call.Arg<Action>()));
        return window;
    }

    private OpenedWindow WindowOn(MonitorArea monitor) => _opened.Single(opened => opened.Monitor == monitor);

    private void SetForeground(MonitorArea monitor) =>
        _foreground.IsForeground(WindowOn(monitor).Window.Handle).Returns(true);

    private void ClearCalls()
    {
        _foreground.ClearReceivedCalls();
        foreach (var opened in _opened)
            opened.Window.ClearReceivedCalls();
    }

    private void AssertForegroundNotTaken() => _foreground.DidNotReceiveWithAnyArgs().Take(default);

    private void AssertReleased(params MonitorArea[] expected)
    {
        var released = _opened.Where(opened =>
            opened.Window.ReceivedCalls().Any(call => call.GetMethodInfo().Name == nameof(IOverlayWindow.Release))
        );
        released.Select(opened => opened.Monitor).ShouldBe(expected, ignoreOrder: true);
    }

    private sealed record OpenedWindow(MonitorArea Monitor, IOverlayWindow Window, Action Deactivated);
}
