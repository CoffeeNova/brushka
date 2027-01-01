namespace Brushka.Windows.Agent.Reset;

internal interface IResetLauncher
{
    // Ends when the UAC dialog was answered. Does nothing while one is open.
    Task Start();
}
