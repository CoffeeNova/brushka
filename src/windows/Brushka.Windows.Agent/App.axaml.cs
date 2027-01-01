using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using Brushka.Windows.Agent.Bootstrap;
using Brushka.Windows.Agent.Hosting;
using Brushka.Windows.Agent.Pairing;
using Brushka.Windows.Agent.Reset;
using Brushka.Windows.Agent.Tray;
using Microsoft.Extensions.DependencyInjection;

namespace Brushka.Windows.Agent;

public sealed partial class App : Application
{
    // Null in the designer, which starts no agent, and in the elevated process.
    internal string? PipeName { get; init; }

    internal bool IsReset { get; init; }

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            if (PipeName is { } pipeName)
                Start(desktop, pipeName);
            else if (IsReset)
                StartReset(desktop);
        }

        base.OnFrameworkInitializationCompleted();
    }

    private static void Start(IClassicDesktopStyleApplicationLifetime desktop, string pipeName)
    {
        var services = new ServiceCollection().AddAgent(code => desktop.Shutdown(code)).BuildServiceProvider();
        var lifetime = services.GetRequiredService<IAgentLifetime>();
        services.GetRequiredService<ITrayPresenter>().Start();
        services.GetRequiredService<IPairingPresenter>().Start();

        // Only Windows raises ShutdownRequested here: the agent's own Shutdown does not.
        desktop.ShutdownRequested += (_, _) => lifetime.SessionEnding();
        desktop.Exit += (_, exit) => exit.ApplicationExitCode = lifetime.ExitCode;

        Dispatcher.UIThread.Post(() => Connect(lifetime, pipeName));
    }

    private static void StartReset(IClassicDesktopStyleApplicationLifetime desktop)
    {
        var services = new ServiceCollection().AddReset().BuildServiceProvider();
        var viewModel = services.GetRequiredService<IResetViewModel>();
        var window = new ResetWindow { DataContext = viewModel };
        viewModel.Finished += (_, _) => window.Close();
        window.Closed += (_, _) => desktop.Shutdown();
        window.Show();
    }

    // Async void: a failure of the connection ends the process instead of leaving a dead icon.
    private static async void Connect(IAgentLifetime lifetime, string pipeName) => await lifetime.Run(pipeName);
}
