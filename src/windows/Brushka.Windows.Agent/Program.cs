using Avalonia;
using Avalonia.Controls;
using Brushka.Windows.Agent.Connection;
using Brushka.Windows.Contracts.Channel;

namespace Brushka.Windows.Agent;

internal static class Program
{
    [STAThread]
    public static int Main(string[] args) =>
        AgentArguments.Parse(args) switch
        {
            AgentArguments arguments => Run(() => new App { PipeName = arguments.PipeName }, args),
            ResetArguments => Run(() => new App { IsReset = true }, args),
            InvalidArgumentsError or null => AgentExitCodes.NoChannel,
        };

    // Used by the Avalonia designer.
    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App>().UsePlatformDetect();

    private static int Run(Func<App> create, string[] args) =>
        AppBuilder
            .Configure(create)
            .UsePlatformDetect()
            .StartWithClassicDesktopLifetime(args, ShutdownMode.OnExplicitShutdown);
}
