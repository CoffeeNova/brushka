#!/usr/bin/env -S dotnet --
// Operates the web panel in Chrome on an Android emulator or a real phone. Development only.
// Usage and steps: docs/operations/android-check.md
#:include shared/CleanupStep.cs
#:include shared/Command.cs
#:include shared/DetachedProcess.cs
#:include shared/DevEnvironment.cs
#:include shared/FileLock.cs
#:include shared/JsonFile.cs
#:include shared/LocalHttp.cs
#:include shared/NodeTools.cs
#:include shared/Poll.cs
#:include shared/Report.cs
#:include shared/Repository.cs
#:include shared/ScriptFailure.cs
#:include android-check/Adb.cs
#:include android-check/CheckFolder.cs
#:include android-check/CheckMark.cs
#:include android-check/CheckPorts.cs
#:include android-check/CheckState.cs
#:include android-check/CommandLine.cs
#:include android-check/DevTools.cs
#:include android-check/DownCommand.cs
#:include android-check/ElementPlace.cs
#:include android-check/FrontTab.cs
#:include android-check/InstallCommand.cs
#:include android-check/OwnProcesses.cs
#:include android-check/PageCommand.cs
#:include android-check/PageTool.cs
#:include android-check/RemoveCommand.cs
#:include android-check/RunningCheck.cs
#:include android-check/Screen.cs
#:include android-check/ScreenCommands.cs
#:include android-check/StatusCommand.cs
#:include android-check/TimeLimit.cs
#:include android-check/TitleMark.cs
#:include android-check/TouchCommands.cs
#:include android-check/UpCommand.cs
#:include android-check/VirtualPhone.cs

using System.Text;

using var cancellation = new CancellationTokenSource();
Console.CancelKeyPress += (_, eventArgs) =>
{
    eventArgs.Cancel = true;
    cancellation.Cancel();
};
Console.OutputEncoding = Encoding.UTF8;

// For every program that this script starts. By default an adb server connects to each paired phone in the network by
// itself, also when the emulator starts it.
Environment.SetEnvironmentVariable("ADB_MDNS_AUTO_CONNECT", "0");
return await Script.Run(args, cancellation.Token);

internal static class Script
{
    public static async Task<int> Run(string[] args, CancellationToken cancellationToken)
    {
        if (CommandLine.Parse(args) is not { } invocation)
        {
            Console.Error.WriteLine(CommandLine.Usage);
            return 2;
        }

        try
        {
            return await Execute(invocation, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            Console.Error.WriteLine("Stopped. The down command removes what was started so far.");
            return 1;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine(exception.Message);
            return 1;
        }
    }

    private static async Task<int> Execute(Invocation invocation, CancellationToken cancellationToken)
    {
        if (!OperatingSystem.IsWindows())
            throw new ScriptFailure("This script runs on Windows only.");

        var folder = await CheckFolder.Find(cancellationToken);
        var store = new CheckStore(folder);
        return invocation switch
        {
            InstallInvocation install => await new InstallCommand(folder, store).Run(install, cancellationToken),
            UpInvocation up => await new UpCommand(folder, store).Run(up, cancellationToken),
            PageInvocation page => await new PageCommand(folder, store).Run(page, cancellationToken),
            TapInvocation tap => await new TouchCommands(folder, store).Tap(tap.Selector, cancellationToken),
            VisibleInvocation visible => await new TouchCommands(folder, store).ShowVisibility(
                visible.Selector,
                cancellationToken
            ),
            RotateInvocation rotate => await new ScreenCommands(folder, store).Rotate(
                rotate.Orientation,
                cancellationToken
            ),
            ScreenshotInvocation screenshot => await new ScreenCommands(folder, store).Capture(
                screenshot.Name,
                cancellationToken
            ),
            StatusInvocation => await new StatusCommand(folder, store).Run(cancellationToken),
            DownInvocation down => await new DownCommand(folder, store).Run(down.Phone, cancellationToken),
            RemoveInvocation => await new RemoveCommand(folder, store).Run(cancellationToken),
        };
    }
}
