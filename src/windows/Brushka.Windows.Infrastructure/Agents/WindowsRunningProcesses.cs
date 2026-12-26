using System.Diagnostics;
using Brushka.Windows.Application.Agents;

namespace Brushka.Windows.Infrastructure.Agents;

internal sealed class WindowsRunningProcesses : IRunningProcesses
{
    public IReadOnlyList<IRunningProcess> List() =>
        [.. Process.GetProcesses().Select(process => new WindowsRunningProcess(process))];
}
