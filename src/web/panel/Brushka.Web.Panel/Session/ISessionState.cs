namespace Brushka.Web.Panel.Session;

internal interface ISessionState
{
    event EventHandler? Changed;

    SessionStatus Status { get; }
}
