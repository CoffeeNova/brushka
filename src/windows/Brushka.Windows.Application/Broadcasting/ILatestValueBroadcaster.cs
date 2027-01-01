namespace Brushka.Windows.Application.Broadcasting;

internal interface ILatestValueBroadcaster<T>
    where T : class
{
    // A value equal to the latest one replaces it and is not sent.
    void Publish(T value);

    // The latest value if there is one, then later changes. Intermediate ones may be skipped.
    IAsyncEnumerable<T> Watch(CancellationToken cancellationToken);
}
