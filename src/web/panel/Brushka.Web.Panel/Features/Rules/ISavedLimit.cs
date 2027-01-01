namespace Brushka.Web.Panel.Features.Rules;

internal interface ISavedLimit
{
    void Report(Guid childId, Guid deviceId);

    // The device whose limit was saved last, or null when it was another child's. Forgets it either way.
    Guid? Take(Guid childId);
}
