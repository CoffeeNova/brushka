namespace Brushka.Web.Panel.Ui;

internal interface IBrowserHistory
{
    // False when the browser refused the call, so that the caller can navigate instead.
    Task<bool> GoBack(CancellationToken cancellationToken);
}
