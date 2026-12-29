using System.Diagnostics;

internal static class DetachedProcess
{
    public static Process Start(ProcessStartInfo startInfo, string logPath)
    {
        using var log = File.OpenHandle(logPath, FileMode.Create, FileAccess.Write, FileShare.ReadWrite);
        startInfo.StartDetached = true;
        // Otherwise the process keeps the output pipe of the script open, and a caller that reads it waits forever.
        startInfo.InheritedHandles = [];
        startInfo.StandardOutputHandle = log;
        startInfo.StandardErrorHandle = log;
        return Process.Start(startInfo) ?? throw new ScriptFailure($"{startInfo.FileName} did not start.");
    }
}
