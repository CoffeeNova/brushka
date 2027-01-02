using Brushka.Windows.Application.Agents;
using Brushka.Windows.Application.Sessions;
using static Brushka.Windows.UnitTests.Sessions.TestSessions;

namespace Brushka.Windows.UnitTests.Agents;

public class AgentSupervisorTests
{
    private SupervisorFixture _fixture = null!;

    [SetUp]
    public void SetUp() => _fixture = new SupervisorFixture();

    [TearDown]
    public async Task TearDown() => await _fixture.DisposeAsync();

    [Test]
    public async Task Run_EndsLeftoversFirst_WhenServiceStarts()
    {
        // Arrange
        _fixture.Sessions.Read(ChildA());

        // Act
        _fixture.Start();
        await _fixture.WaitForStart(1);

        // Assert
        Received.InOrder(() =>
        {
            _fixture.Leftovers.EndAll(Arg.Any<CancellationToken>());
            _fixture.Processes.Start(Arg.Any<AgentLaunch>());
        });
        _fixture.Launches.ShouldAllBe(launch => launch.Executable == SupervisorFixture.Executable);
    }

    [Test]
    public async Task Run_StartsAgentInEachSession_WhenTwoUsersAreSignedIn()
    {
        // Arrange
        _fixture.Sessions.Read(ChildA(), ChildB());

        // Act
        _fixture.Start();
        await _fixture.WaitForStart(1);
        await _fixture.WaitForStart(2);

        // Assert
        _fixture.Starts.ShouldBe([1, 2], ignoreOrder: true);
    }

    [Test]
    public async Task Run_StartsAgent_WhenUserSignsInLater()
    {
        // Arrange
        _fixture.Start();
        var startsBefore = _fixture.Starts;

        // Act
        _fixture.Sessions.Read(ChildA());
        await _fixture.WaitForStart(1);

        // Assert
        startsBefore.ShouldBeEmpty();
        _fixture.Starts.ShouldBe([1]);
    }

    [Test]
    public async Task Run_KeepsAgent_WhenOnlyLockAndConsoleStateChange()
    {
        // Arrange
        _fixture.Sessions.Read(ChildA());
        _fixture.Start();
        var agent = await _fixture.WaitForStart(1);

        // Act
        _fixture.Sessions.Read(ChildA(console: false, SessionLockState.Locked));
        _fixture.Sessions.Read(ChildA(console: false, SessionLockState.Locked), ChildB(console: true));
        await _fixture.WaitForStart(2);

        // Assert
        _fixture.Starts.ShouldBe([1, 2]);
        agent.Process.DidNotReceive().Terminate();
    }

    [Test]
    public async Task Run_RestartsWithGrowingDelays_WhenAgentKeepsExiting()
    {
        // Arrange
        _fixture.Sessions.Read(ChildA());
        _fixture.Start();

        // Act
        var delays = await ExitRepeatedly(6);

        // Assert
        delays.ShouldBe([1, 2, 5, 10, 10, 10]);
    }

    [Test]
    public async Task Run_DoesNotRestartEarly_WhenDelayIsNotOver()
    {
        // Arrange
        _fixture.Sessions.Read(ChildA());
        _fixture.Start();
        var agent = await _fixture.WaitForStart(1);
        agent.Exit();
        await _fixture.Time.WaitForDelay(Token);

        // Act
        _fixture.Time.Advance(TimeSpan.FromMilliseconds(999));
        await Task.Delay(50, Token); // A wrong restart would run on the thread pool.
        var startsBefore = _fixture.Starts;
        _fixture.Time.Advance(TimeSpan.FromMilliseconds(1));
        await _fixture.WaitForStart(1);

        // Assert
        startsBefore.ShouldBe([1]);
        _fixture.Starts.ShouldBe([1, 1]);
    }

    [Test]
    public async Task Run_RestartsAfterOneSecond_WhenAgentRanForSixtySeconds()
    {
        // Arrange
        _fixture.Sessions.Read(ChildA());
        _fixture.Start();
        await ExitRepeatedly(3);
        var agent = await _fixture.WaitForStart(1);

        // Act
        _fixture.Time.Advance(TimeSpan.FromSeconds(60));
        agent.Exit();
        var delay = await _fixture.PassDelay();

        // Assert
        delay.ShouldBe(1);
    }

    [Test]
    public async Task Run_RetriesWithGrowingDelays_WhenStartFails()
    {
        // Arrange
        _fixture.FailStart(1, new AgentStartFailedError(AgentStartStep.CreateProcess, 2));
        _fixture.Sessions.Read(ChildA());

        // Act
        _fixture.Start();
        var first = await _fixture.PassDelay();
        var second = await _fixture.PassDelay();
        var third = await _fixture.Time.WaitForDelay(Token);
        _fixture.RecoverStart(1);
        _fixture.Time.Advance(third);
        await _fixture.WaitForStart(1);

        // Assert
        new[] { first, second, third.TotalSeconds }.ShouldBe([1, 2, 5]);
        _fixture.Starts.Count.ShouldBe(4);
    }

    [Test]
    public async Task Run_StartsDelaysFromOneSecond_WhenAnotherSessionHasLongerDelays()
    {
        // Arrange
        _fixture.FailStart(1, new SessionWithoutUser());
        _fixture.FailStart(2, new SessionWithoutUser());
        _fixture.Sessions.Read(ChildA());
        _fixture.Start();
        await _fixture.PassDelay();
        await _fixture.PassDelay();
        var longer = await _fixture.Time.WaitForDelay(Token);

        // Act
        _fixture.Sessions.Read(ChildA(), ChildB());
        var delay = await _fixture.Time.WaitForDelay(Token);

        // Assert
        longer.ShouldBe(TimeSpan.FromSeconds(5));
        delay.ShouldBe(TimeSpan.FromSeconds(1));
    }

    [Test]
    public async Task Run_RetriesStart_WhenSessionHasNoUser()
    {
        // Arrange
        _fixture.FailStart(1, new SessionWithoutUser());
        _fixture.Sessions.Read(ChildA());

        // Act
        _fixture.Start();
        var delay = await _fixture.Time.WaitForDelay(Token);
        _fixture.RecoverStart(1);
        _fixture.Time.Advance(delay);
        await _fixture.WaitForStart(1);

        // Assert
        delay.ShouldBe(TimeSpan.FromSeconds(1));
        _fixture.Starts.ShouldBe([1, 1]);
    }

    [Test]
    public async Task Run_StartsOtherSession_WhenOneSessionFails()
    {
        // Arrange
        _fixture.FailStart(1, new AgentStartFailedError(AgentStartStep.CreateProcess, 2));
        _fixture.Sessions.Read(ChildA(), ChildB());

        // Act
        _fixture.Start();
        var other = await _fixture.WaitForStart(2);
        await _fixture.PassDelay();
        await _fixture.PassDelay();

        // Assert
        other.Process.DidNotReceive().Terminate();
        _fixture.Starts.Count(session => session == 2).ShouldBe(1);
    }

    [Test]
    public async Task Run_EndsAgent_WhenSessionEnds()
    {
        // Arrange
        _fixture.Sessions.Read(ChildA(), ChildB());
        _fixture.Start();
        var ended = await _fixture.WaitForStart(1);
        var kept = await _fixture.WaitForStart(2);

        // Act
        _fixture.Sessions.Read(ChildB());
        await ended.Disposed.WaitAsync(TimeSpan.FromSeconds(5), Token);

        // Assert
        ended.Process.Received(1).Terminate();
        kept.Process.DidNotReceive().Terminate();
    }

    [Test]
    public async Task Run_DoesNotRestart_WhenSessionEndsDuringDelay()
    {
        // Arrange
        _fixture.Sessions.Read(ChildA());
        _fixture.Start();
        var agent = await _fixture.WaitForStart(1);
        agent.Exit();
        await _fixture.Time.WaitForDelay(Token);

        // Act
        _fixture.Sessions.Read(ChildB());
        await _fixture.WaitForStart(2);
        _fixture.Time.Advance(TimeSpan.FromMinutes(1));

        // Assert
        _fixture.Starts.ShouldBe([1, 2]);
    }

    [Test]
    public async Task Run_ReplacesAgent_WhenSessionNumberIsReusedByAnotherUser()
    {
        // Arrange
        _fixture.Sessions.Read(ChildA());
        _fixture.Start();
        var old = await _fixture.WaitForStart(1);

        // Act
        _fixture.Sessions.Read(new SessionReading(1, SidB, IsActiveConsole: true, SessionLockState.Unlocked));
        await _fixture.WaitForStart(1);

        // Assert
        Received.InOrder(() =>
        {
            _fixture.Channels.Open(1, SidA);
            old.Process.Terminate();
            _fixture.Channels.Open(1, SidB);
        });
        _fixture.Starts.ShouldBe([1, 1]);
    }

    [Test]
    public async Task Run_StartsOtherSession_WhenEndedAgentStillRuns()
    {
        // Arrange
        _fixture.Sessions.Read(ChildA());
        _fixture.Start();
        var ended = await _fixture.WaitForStart(1);
        ended.IgnoresTerminate = true;

        // Act
        _fixture.Sessions.Read(ChildB());
        await _fixture.WaitForStart(2);
        var endedWasRunning = !ended.Disposed.IsCompleted;
        ended.Exit();

        // Assert
        endedWasRunning.ShouldBeTrue();
    }

    [Test]
    public async Task Run_WaitsForOldAgent_WhenReusedSessionStillHasOne()
    {
        // Arrange
        _fixture.Sessions.Read(ChildA());
        _fixture.Start();
        var old = await _fixture.WaitForStart(1);
        old.IgnoresTerminate = true;

        // Act
        _fixture.Sessions.Read(new SessionReading(1, SidB, IsActiveConsole: true, SessionLockState.Unlocked));
        await _fixture.Time.WaitForDelay(Token);
        await Task.Delay(50, Token); // A wrong start would run on the thread pool.
        var startsBefore = _fixture.Starts;
        old.Exit();
        await _fixture.WaitForStart(1);

        // Assert
        startsBefore.ShouldBe([1]);
        _fixture.Starts.ShouldBe([1, 1]);
    }

    [Test]
    public async Task Run_StartsNewAgent_WhenOldAgentOfReusedSessionOutlivesExitLimit()
    {
        // Arrange
        _fixture.Sessions.Read(ChildA());
        _fixture.Start();
        var old = await _fixture.WaitForStart(1);
        old.IgnoresTerminate = true;

        // Act
        _fixture.Sessions.Read(new SessionReading(1, SidB, IsActiveConsole: true, SessionLockState.Unlocked));
        var limit = await _fixture.PassDelay();
        await _fixture.WaitForStart(1);

        // Assert
        limit.ShouldBe(5);
        _fixture.Starts.ShouldBe([1, 1]);
    }

    [Test]
    public async Task Run_EndsAllAgentsAndReturns_WhenCancelled()
    {
        // Arrange
        _fixture.Sessions.Read(ChildA(), ChildB());
        _fixture.Start();
        AgentRun[] agents = [await _fixture.WaitForStart(1), await _fixture.WaitForStart(2)];

        // Act
        await _fixture.Stop();

        // Assert
        foreach (var agent in agents)
        {
            agent.Process.Received(1).Terminate();
            agent.Process.Received(1).Dispose();
        }

        _fixture.Running.IsCompletedSuccessfully.ShouldBeTrue();
    }

    [Test]
    public async Task Run_ReturnsAfterFiveSeconds_WhenAgentIgnoresEnd()
    {
        // Arrange
        _fixture.Sessions.Read(ChildA());
        _fixture.Start();
        var agent = await _fixture.WaitForStart(1);
        agent.IgnoresTerminate = true;

        // Act
        await _fixture.Cancel();
        var limit = await _fixture.PassDelay();
        await _fixture.WaitForEnd();

        // Assert
        limit.ShouldBe(5);
        agent.Process.Received(1).Dispose();
    }

    [Test]
    public async Task Run_Throws_WhenSupervisionOfOneSessionThrows()
    {
        // Arrange
        _fixture.Sessions.Read(ChildB());
        _fixture.Start();
        var other = await _fixture.WaitForStart(2);
        _fixture.ThrowOnStart(1, new InvalidOperationException("boom"));

        // Act and Assert
        _fixture.Sessions.Read(ChildA(), ChildB());
        var exception = await Should.ThrowAsync<InvalidOperationException>(_fixture.WaitForEnd);
        exception.Message.ShouldBe("boom");
        other.Process.Received(1).Terminate();
        other.Process.Received(1).Dispose();
    }

    [Test]
    public async Task Run_OpensNewChannelForEachStart_WhenAgentRestarts()
    {
        // Arrange
        _fixture.Sessions.Read(ChildA());
        _fixture.Start();
        var first = await _fixture.WaitForStart(1);

        // Act
        first.Exit();
        await _fixture.PassDelay();
        var second = await _fixture.WaitForStart(1);

        // Assert
        await first.Channel.Received(1).Serve(first.Process.Id, Arg.Any<CancellationToken>());
        first.Channel.Received(1).Dispose();
        _fixture.Channels.Received(2).Open(1, SidA);
        second.Channel.PipeName.ShouldNotBe(first.Channel.PipeName);
        _fixture.Launches[0].CommandLine.ShouldEndWith($"--pipe {first.Channel.PipeName}");
        _fixture.Launches[1].CommandLine.ShouldEndWith($"--pipe {second.Channel.PipeName}");
    }

    [Test]
    public async Task Run_EndsAndRestartsAgent_WhenAgentIsSilent()
    {
        // Arrange
        _fixture.Sessions.Read(ChildA());
        _fixture.Start();
        var agent = await _fixture.WaitForStart(1);

        // Act
        agent.Silence();
        var delay = await _fixture.PassDelay();
        await _fixture.WaitForStart(1);

        // Assert
        delay.ShouldBe(1);
        agent.Process.Received(1).Terminate();
        agent.Channel.Received(1).Dispose();
    }

    [Test]
    public async Task Run_KeepsOtherAgent_WhenOneIsSilent()
    {
        // Arrange
        _fixture.Sessions.Read(ChildA(), ChildB());
        _fixture.Start();
        var silent = await _fixture.WaitForStart(1);
        var other = await _fixture.WaitForStart(2);

        // Act
        silent.Silence();
        await _fixture.PassDelay();
        await _fixture.WaitForStart(1);

        // Assert
        silent.Process.Received(1).Terminate();
        other.Process.DidNotReceive().Terminate();
    }

    [Test]
    public async Task Run_DoesNotStartAgent_WhenSessionEndsAfterExitCode3()
    {
        // Arrange
        _fixture.Sessions.Read(ChildA());
        _fixture.Start();
        var agent = await _fixture.WaitForStart(1);
        agent.Exit(3);
        await _fixture.Time.WaitForDelay(Token);

        // Act
        _fixture.Sessions.Read(ChildB());
        await _fixture.WaitForStart(2);
        _fixture.Time.Advance(TimeSpan.FromSeconds(60));

        // Assert
        await Task.Delay(50, Token); // A wrong start would run on the thread pool.
        _fixture.Starts.ShouldBe([1, 2]);
    }

    [Test]
    public async Task Run_StartsAgentAfterThirtySeconds_WhenSessionStaysAfterExitCode3()
    {
        // Arrange
        _fixture.Sessions.Read(ChildA());
        _fixture.Start();

        // Act
        var before = await ExitWith(0);
        var sessionEnding = await ExitWith(3);
        var after = await ExitWith(0);

        // Assert
        new[] { before, sessionEnding, after }.ShouldBe([1, 30, 2]);
    }

    [Test]
    public async Task Run_KeepsOtherAgent_WhenOneUserSignsOut()
    {
        // Arrange
        _fixture.Sessions.Read(ChildA(), ChildB());
        _fixture.Start();
        var leaving = await _fixture.WaitForStart(1);
        var staying = await _fixture.WaitForStart(2);
        leaving.Exit(3);
        await _fixture.Time.WaitForDelay(Token);

        // Act
        // The start of session 3 shows that the sign-out of session 1 has been applied.
        _fixture.Sessions.Read(ChildB(), new SessionReading(3, SidA, IsActiveConsole: false, SessionLockState.Locked));
        await _fixture.WaitForStart(3);
        _fixture.Time.Advance(TimeSpan.FromSeconds(60));

        // Assert
        await Task.Delay(50, Token); // A wrong end or start would run on the thread pool.
        staying.Process.DidNotReceive().Terminate();
        _fixture.Starts.ShouldBe([1, 2, 3], ignoreOrder: true);
    }

    [Test]
    public async Task Run_RetriesWithDelays_WhenPipeCannotBeCreated()
    {
        // Arrange
        _fixture.FailPipe(1, 5);
        _fixture.Sessions.Read(ChildA());

        // Act
        _fixture.Start();
        var first = await _fixture.PassDelay();
        var second = await _fixture.PassDelay();
        await _fixture.Time.WaitForDelay(Token);

        // Assert
        new[] { first, second }.ShouldBe([1, 2]);
        _fixture.Starts.ShouldBeEmpty();
    }

    [Test]
    public async Task Run_Fails_WhenChannelThrows()
    {
        // Arrange
        _fixture.Sessions.Read(ChildA());
        _fixture.Start();
        var agent = await _fixture.WaitForStart(1);

        // Act and Assert
        agent.BreakChannel(new InvalidOperationException("boom"));
        var exception = await Should.ThrowAsync<InvalidOperationException>(_fixture.WaitForEnd);
        exception.Message.ShouldBe("boom");
        agent.Process.Received(1).Terminate();
    }

    [Test]
    public async Task Run_ForgetsOverlay_WhenSignInEnds()
    {
        // Arrange
        _fixture.Sessions.Read(ChildA(), ChildB());
        _fixture.Start();
        await _fixture.WaitForStart(1);
        await _fixture.WaitForStart(2);

        // Act
        // The start of session 3 shows that the sign-out of session 1 has been applied.
        _fixture.Sessions.Read(ChildB(), new SessionReading(3, SidA, IsActiveConsole: false, SessionLockState.Locked));
        await _fixture.WaitForStart(3);

        // Assert
        _fixture.Overlays.Received().Forget(1, SidA);
        _fixture.Overlays.DidNotReceive().Forget(2, SidB);
    }

    [Test]
    public async Task Run_KeepsOverlay_WhenAgentRestarts()
    {
        // Arrange
        _fixture.Sessions.Read(ChildA());
        _fixture.Start();

        // Act
        await ExitRepeatedly(2);
        await _fixture.WaitForStart(1);

        // Assert
        _fixture.Overlays.DidNotReceiveWithAnyArgs().Forget(default, default!);
    }

    private static CancellationToken Token => TestContext.CurrentContext.CancellationToken;

    // Returns the delay before the next start.
    private async Task<double> ExitWith(int exitCode)
    {
        var agent = await _fixture.WaitForStart(1);
        agent.Exit(exitCode);
        return await _fixture.PassDelay();
    }

    private async Task<IReadOnlyList<double>> ExitRepeatedly(int count)
    {
        List<double> delays = [];
        for (var i = 0; i < count; i++)
        {
            var agent = await _fixture.WaitForStart(1);
            agent.Exit();
            delays.Add(await _fixture.PassDelay());
        }

        return delays;
    }
}
