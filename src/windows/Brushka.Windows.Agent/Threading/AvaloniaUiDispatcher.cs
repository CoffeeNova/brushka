using Avalonia.Threading;

namespace Brushka.Windows.Agent.Threading;

internal sealed class AvaloniaUiDispatcher : IUiDispatcher
{
    public void Post(Action action) => Dispatcher.UIThread.Post(action);

    public async Task Run(Action action, CancellationToken cancellationToken) =>
        await Dispatcher.UIThread.InvokeAsync(action, DispatcherPriority.Normal, cancellationToken);
}
