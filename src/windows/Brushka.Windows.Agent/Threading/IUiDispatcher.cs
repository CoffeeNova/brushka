namespace Brushka.Windows.Agent.Threading;

internal interface IUiDispatcher
{
    void Post(Action action);

    Task Run(Action action, CancellationToken cancellationToken);
}
