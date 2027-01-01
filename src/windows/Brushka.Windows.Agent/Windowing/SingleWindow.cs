namespace Brushka.Windows.Agent.Windowing;

internal sealed class SingleWindow<TWindow> : ISingleWindow<TWindow>
    where TWindow : class, IShownWindow
{
    private TWindow? _open;

    public void Show(Func<TWindow> create, Action<TWindow>? closed = null)
    {
        if (_open is not null)
        {
            _open.Activate();
            return;
        }

        var window = create();
        window.Closed += (_, _) =>
        {
            _open = null;
            closed?.Invoke(window);
        };
        _open = window;
        window.Show();
    }
}
