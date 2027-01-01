using System.Runtime.CompilerServices;
using System.Threading.Channels;

namespace Brushka.Windows.Application.Broadcasting;

internal sealed class LatestValueBroadcaster<T> : ILatestValueBroadcaster<T>
    where T : class
{
    private readonly Lock _gate = new();
    private readonly List<Channel<T>> _subscribers = [];
    private T? _latest;

    public void Publish(T value)
    {
        lock (_gate)
        {
            var isEqual = EqualityComparer<T>.Default.Equals(value, _latest);
            _latest = value;
            if (isEqual)
                return;

            foreach (var subscriber in _subscribers)
                subscriber.Writer.TryWrite(value);
        }
    }

    public async IAsyncEnumerable<T> Watch([EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var subscriber = Subscribe();
        try
        {
            await foreach (var value in subscriber.Reader.ReadAllAsync(cancellationToken))
                yield return value;
        }
        finally
        {
            Unsubscribe(subscriber);
        }
    }

    private Channel<T> Subscribe()
    {
        var subscriber = Channel.CreateBounded<T>(
            new BoundedChannelOptions(1) { FullMode = BoundedChannelFullMode.DropOldest }
        );
        lock (_gate)
        {
            _subscribers.Add(subscriber);
            if (_latest is not null)
                subscriber.Writer.TryWrite(_latest);
        }

        return subscriber;
    }

    private void Unsubscribe(Channel<T> subscriber)
    {
        lock (_gate)
            _subscribers.Remove(subscriber);
    }
}
