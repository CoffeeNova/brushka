#!/usr/bin/env -S dotnet --
// Operates the web panel in Chrome on an Android emulator or a real phone. Development only.
// Usage and steps: docs/operations/android-check.md
#:include shared/CleanupStep.cs
#:include shared/Command.cs
#:include shared/DetachedProcess.cs
#:include shared/DevEnvironment.cs
#:include shared/FileLock.cs
#:include shared/LocalHttp.cs
#:include shared/NodeTools.cs
#:include shared/Report.cs
#:include shared/Repository.cs
#:include shared/ScriptFailure.cs
#:include android-check/CheckFolder.cs
#:include android-check/CheckState.cs
#:include android-check/CommandLine.cs
#:include android-check/InstallCommand.cs
#:include android-check/RemoveCommand.cs
#:include android-check/StatusCommand.cs
#:include android-check/VirtualPhone.cs

using System.Text;

using var cancellation = new CancellationTokenSource();
Console.CancelKeyPress += (_, eventArgs) =>
{
    eventArgs.Cancel = true;
    cancellation.Cancel();
};
Console.OutputEncoding = Encoding.UTF8;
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
            StatusInvocation => await new StatusCommand(folder, store).Run(cancellationToken),
            RemoveInvocation => await new RemoveCommand(folder, store).Run(cancellationToken),
        };
    }
}
