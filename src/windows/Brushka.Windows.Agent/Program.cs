using Avalonia;
using Avalonia.Controls;
using Brushka.Windows.Agent.Connection;
using Brushka.Windows.Contracts.Channel;

namespace Brushka.Windows.Agent;

internal static class Program
{
    // Only the service knows the pipe name, so an agent without one has nothing to do.
    [STAThread]
    public static int Main(string[] args)
    {
        if (AgentArguments.Parse(args) is not AgentArguments arguments)
            return AgentExitCodes.NoChannel;

        return AppBuilder
            .Configure(() => new App { PipeName = arguments.PipeName })
            .UsePlatformDetect()
            .StartWithClassicDesktopLifetime(args, ShutdownMode.OnExplicitShutdown);
    }

    // Used by the Avalonia designer.
    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App>().UsePlatformDetect();
}
