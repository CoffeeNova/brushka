using System.ComponentModel;
using Brushka.Windows.Application.Agents;
using Brushka.Windows.Contracts.Channel;
using Microsoft.Win32.SafeHandles;

namespace Brushka.Windows.Infrastructure.Agents;

internal sealed class WindowsAgentProcess : IAgentProcess
{
    private const int AccessDenied = 5;

    // What Windows reports for an agent it ends at a sign-out, and for one started in a session that is closing.
    // https://learn.microsoft.com/en-us/openspecs/windows_protocols/ms-erref/596a1078-e883-4972-9bbc-49e60bebca55
    private const int TerminatedAtSignOut = 0x40010004; // DBG_TERMINATE_PROCESS
    private const int StartedAtSignOut = unchecked((int)0xC000026B); // STATUS_DLL_INIT_FAILED_LOGOFF

    private readonly SafeProcessHandle _process;

    // Takes over the handle from the creation of the process: opening the process again by its ID may be refused.
    public WindowsAgentProcess(SafeProcessHandle process, int id)
    {
        _process = process;
        Id = id;
    }

    public int Id { get; }

    public async Task<int> WaitForExit(CancellationToken cancellationToken)
    {
        var status = await _process.WaitForExitAsync(cancellationToken);
        return status.ExitCode is TerminatedAtSignOut or StartedAtSignOut
            ? AgentExitCodes.SessionEnding
            : status.ExitCode;
    }

    // The handle has full access, so a denied access means that the process is already exiting, for example at sign-out.
    // Kill ignores that only once the process has an exit code.
    public void Terminate()
    {
        try
        {
            _process.Kill();
        }
        catch (Win32Exception exception) when (exception.NativeErrorCode == AccessDenied)
        {
            // Nothing is lost: the caller waits for the exit and reports a process that stays.
        }
    }

    public void Dispose() => _process.Dispose();
}
