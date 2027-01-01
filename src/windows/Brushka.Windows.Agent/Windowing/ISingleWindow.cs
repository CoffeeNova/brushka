namespace Brushka.Windows.Agent.Windowing;

internal interface ISingleWindow<TWindow>
    where TWindow : class, IShownWindow
{
    // Activates the open window. Without one, creates and shows a new one.
    void Show(Func<TWindow> create, Action<TWindow>? closed = null);
}
