using System.ComponentModel;
using System.Diagnostics;

// Processes started from the tools of this installation. The developer can run another emulator or adb server.
internal static class OwnProcesses
{
    public static bool Exist(string folder)
    {
        var processes = Find(folder);
        processes.ForEach(process => process.Dispose());
        return processes.Count > 0;
    }

    public static async Task Kill(string folder, CancellationToken cancellationToken)
    {
        foreach (var process in Find(folder))
        {
            using (process)
            {
                process.Kill();
                await process.WaitForExitAsync(cancellationToken);
            }
        }
    }

    private static List<Process> Find(string folder)
    {
        var own = new List<Process>();
        foreach (var process in Process.GetProcesses())
        {
            if (IsIn(folder + Path.DirectorySeparatorChar, process))
                own.Add(process);
            else
                process.Dispose();
        }

        return own;
    }

    private static bool IsIn(string folder, Process process)
    {
        try
        {
            return process.MainModule?.FileName.StartsWith(folder, StringComparison.OrdinalIgnoreCase) == true;
        }
        // Belongs to the system or has just exited: not started by this user's installation.
        catch (Exception exception) when (exception is Win32Exception or InvalidOperationException)
        {
            return false;
        }
    }
}
