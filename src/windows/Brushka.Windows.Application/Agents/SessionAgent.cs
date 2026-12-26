using System.Diagnostics;
using Brushka.Windows.Application.Sessions;
using Brushka.Windows.Contracts.Channel;
using Microsoft.Extensions.Logging;

namespace Brushka.Windows.Application.Agents;

internal sealed class SessionAgent : ISessionAgent
{
    private readonly SignIn _signIn;
    private readonly IAgentChannelFactory _channels;
    private readonly IAgentProcesses _processes;
    private readonly AgentExecutable _executable;
    private readonly IRestartBackoff _backoff;
    private readonly TimeProvider _time;
    private readonly ILogger<SessionAgent> _logger;
    private RestartDelay? _lastDelay;
    private AgentStartFailedError? _reportedFailure;
    private PipeCreationFailedError? _reportedPipeFailure;
    private bool _reportedSilence;

    public SessionAgent(
        SignIn signIn,
        IAgentChannelFactory channels,
        IAgentProcesses processes,
        AgentExecutable executable,
        IRestartBackoff backoff,
        TimeProvider time,
        ILogger<SessionAgent> logger
    )
    {
        _signIn = signIn;
        _channels = channels;
        _processes = processes;
        _executable = executable;
        _backoff = backoff;
        _time = time;
        _logger = logger;
    }

    public async Task Run(CancellationToken cancellationToken)
    {
        try
        {
            while (!cancellationToken.IsCancellationRequested)
                await StartAndWait(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // The session or the service ends. A running agent has been ended before the exception gets here.
        }
    }

    private async Task StartAndWait(CancellationToken cancellationToken)
    {
        var outcome = await RunOnce(cancellationToken);
        await (
            outcome switch
            {
                AgentExited exited => PauseAfterExit(exited, cancellationToken),
                SessionWithoutUser => Pause(cancellationToken),
                AgentStartFailedError error => PauseAfterFailure(error, cancellationToken),
                PipeCreationFailedError error => PauseAfterPipeFailure(error, cancellationToken),
                null => throw new UnreachableException(),
            }
        );
    }

    private Task<RunOutcome> RunOnce(CancellationToken cancellationToken) =>
        _channels.Open(_signIn.SessionId, _signIn.UserSid) switch
        {
            AgentChannelOpened opened => StartOn(opened.Channel, cancellationToken),
            PipeCreationFailedError error => Task.FromResult<RunOutcome>(error),
            null => throw new UnreachableException(),
        };

    private async Task<RunOutcome> StartOn(IAgentChannel channel, CancellationToken cancellationToken)
    {
        using (channel)
        {
            _reportedPipeFailure = null;
            var startedAt = _time.GetTimestamp();
            var launch = AgentLaunch.Create(_executable.Path, channel.PipeName, _signIn.SessionId);
            return _processes.Start(launch) switch
            {
                AgentStarted started => await Follow(started.Process, channel, startedAt, cancellationToken),
                SessionWithoutUser withoutUser => withoutUser,
                AgentStartFailedError error => error,
                null => throw new UnreachableException(),
            };
        }
    }

    private async Task<RunOutcome> Follow(
        IAgentProcess process,
        IAgentChannel channel,
        long startedAt,
        CancellationToken cancellationToken
    )
    {
        _reportedFailure = null;
        _logger.LogInformation("Agent started in session {SessionId}.", _signIn.SessionId);
        using (process)
        {
            var exitCode = await Watch(process, channel, cancellationToken);
            return new AgentExited(exitCode, _time.GetElapsedTime(startedAt));
        }
    }

    // Returns the exit code, or null when the agent was silent. An agent that has not exited is ended on the way out.
    private async Task<int?> Watch(IAgentProcess process, IAgentChannel channel, CancellationToken cancellationToken)
    {
        using var watching = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var exit = process.WaitForExit(watching.Token);
        var silence = channel.WaitForSilence(watching.Token);
        var serving = channel.Serve(process.Id, watching.Token);
        try
        {
            var first = await Task.WhenAny(exit, silence, serving);
            await first;
            return first == exit ? await exit : ReportSilence(channel);
        }
        finally
        {
            await StopWatching(process, exit, Task.WhenAll(silence, serving), watching);
            _reportedSilence &= !channel.HasHeartbeat;
        }
    }

    private async Task StopWatching(
        IAgentProcess process,
        Task exit,
        Task channelTasks,
        CancellationTokenSource watching
    )
    {
        await watching.CancelAsync();
        if (!exit.IsCompletedSuccessfully)
            await End(process);

        await Stopped(channelTasks, watching.Token);
    }

    private static async Task Stopped(Task tasks, CancellationToken cancellationToken)
    {
        try
        {
            await tasks;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Nothing is lost: both were told to stop.
        }
    }

    private int? ReportSilence(IAgentChannel channel)
    {
        _reportedSilence &= !channel.HasHeartbeat;
        if (!_reportedSilence)
            _logger.LogWarning("The agent in session {SessionId} does not respond and is ended.", _signIn.SessionId);

        _reportedSilence = true;
        return null;
    }

    private async Task PauseAfterExit(AgentExited exited, CancellationToken cancellationToken)
    {
        if (exited.ExitCode == AgentExitCodes.SessionEnding)
        {
            await PauseForSessionEnd(cancellationToken);
            return;
        }

        var delay = NextDelay(exited.RunTime);
        var pause = Task.Delay(delay, _time, cancellationToken);
        _logger.LogInformation(
            "Agent exited in session {SessionId} with code {ExitCode}, next start in {DelaySeconds} seconds.",
            _signIn.SessionId,
            exited.ExitCode,
            delay.TotalSeconds
        );
        await pause;
    }

    private async Task PauseForSessionEnd(CancellationToken cancellationToken)
    {
        var pause = Task.Delay(AgentLimits.SessionEndPause, _time, cancellationToken);
        _logger.LogInformation(
            "Agent left session {SessionId} because the session is ending, next start in {DelaySeconds} seconds if it stays.",
            _signIn.SessionId,
            AgentLimits.SessionEndPause.TotalSeconds
        );
        await pause;
    }

    private Task PauseAfterFailure(AgentStartFailedError error, CancellationToken cancellationToken)
    {
        if (error != _reportedFailure)
        {
            _reportedFailure = error;
            _logger.LogWarning(
                "Agent start failed in session {SessionId} at {Step} with error {Win32Error}.",
                _signIn.SessionId,
                error.Step,
                error.Win32Error
            );
        }

        return Pause(cancellationToken);
    }

    private Task PauseAfterPipeFailure(PipeCreationFailedError error, CancellationToken cancellationToken)
    {
        if (error != _reportedPipeFailure)
        {
            _reportedPipeFailure = error;
            _logger.LogWarning(
                "Agent pipe creation failed in session {SessionId} with error {Win32Error}.",
                _signIn.SessionId,
                error.Win32Error
            );
        }

        return Pause(cancellationToken);
    }

    private Task Pause(CancellationToken cancellationToken) =>
        Task.Delay(NextDelay(TimeSpan.Zero), _time, cancellationToken);

    private TimeSpan NextDelay(TimeSpan runTime)
    {
        _lastDelay = _backoff.Next(_lastDelay, runTime);
        return _lastDelay.Duration;
    }

    private async Task End(IAgentProcess process)
    {
        process.Terminate();
        using var waiting = new CancellationTokenSource();
        try
        {
            await process
                .WaitForExit(waiting.Token)
                .WaitAsync(AgentLimits.MaximumExitTime, _time, CancellationToken.None);
        }
        catch (TimeoutException)
        {
            await waiting.CancelAsync();
            _logger.LogWarning("The ended agent in session {SessionId} is still running.", _signIn.SessionId);
        }
    }

    private sealed record AgentExited(int? ExitCode, TimeSpan RunTime);

    private union RunOutcome(AgentExited, SessionWithoutUser, AgentStartFailedError, PipeCreationFailedError);
}
