namespace Brushka.Web.Panel.Session;

internal interface ISessionStarter
{
    Task Start(CancellationToken cancellationToken);
}
