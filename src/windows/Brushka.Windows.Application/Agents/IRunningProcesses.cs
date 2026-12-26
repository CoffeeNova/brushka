namespace Brushka.Windows.Application.Agents;

public interface IRunningProcesses
{
    // The processes of all sessions. The caller disposes them.
    IReadOnlyList<IRunningProcess> List();
}
