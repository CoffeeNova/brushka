using System.Diagnostics;

namespace Brushka.Web.Panel.Features.Devices;

internal union OpenQuestion(ChoosingAccount, RemovingAccount)
{
    public Guid AskedChildId =>
        this switch
        {
            ChoosingAccount choosing => choosing.ChildId,
            RemovingAccount removing => removing.ChildId,
            null => throw new UnreachableException(),
        };
}

internal sealed record ChoosingAccount(Guid ChildId);

internal sealed record RemovingAccount(Guid ChildId, Guid AccountId);

// Without a child, the account is taken from the one it has.
internal sealed record AccountLink(Guid AccountId, Guid? ChildId);
