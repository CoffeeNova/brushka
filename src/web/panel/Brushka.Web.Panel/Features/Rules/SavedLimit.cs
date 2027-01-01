namespace Brushka.Web.Panel.Features.Rules;

internal sealed class SavedLimit : ISavedLimit
{
    private (Guid ChildId, Guid DeviceId)? _saved;

    public void Report(Guid childId, Guid deviceId) => _saved = (childId, deviceId);

    public Guid? Take(Guid childId)
    {
        var saved = _saved;
        _saved = null;
        return saved is { } last && last.ChildId == childId ? last.DeviceId : null;
    }
}
