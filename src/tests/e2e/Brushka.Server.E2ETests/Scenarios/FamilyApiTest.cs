using System.Net;

namespace Brushka.Server.E2ETests.Scenarios;

public abstract class FamilyApiTest : ApiTest
{
    private FamilyOwner? _owner;

    [OneTimeSetUp]
    public async Task SetUpFamily()
    {
        _owner = await NewOwner(TestContext.CurrentContext.CancellationToken);
    }

    private protected FamilyOwner Owner => _owner ?? throw new InvalidOperationException("The family is not set up.");

    private protected async Task<MappedPc> NewMappedPc(CancellationToken cancellationToken)
    {
        var childId = await FamilySetup.AddChild(Api, Owner, "Masha", cancellationToken);
        var paired = await Pair(Owner, "Laptop", cancellationToken);
        var accountId = await DeviceAccountSteps.ReportOne(Owner, paired, SyncSteps.Sid, cancellationToken);
        await DeviceAccountSteps.MapRequired(Owner, paired, accountId, childId, cancellationToken);
        return new MappedPc(paired, accountId, childId);
    }

    private protected async Task LimitChild(MappedPc pc, CancellationToken cancellationToken)
    {
        var tag = await PolicySteps.ReadTag(Owner.Parent, pc.ChildId, cancellationToken);
        var body = PolicySteps.Body(120, (pc.Paired.DeviceId, 1440));
        var reply = await PolicySteps.Save(Owner.Parent, pc.ChildId, tag, body, cancellationToken);
        reply.Require(HttpStatusCode.OK, "Saving a policy");
    }
}

internal sealed record MappedPc(PairedPc Paired, Guid AccountId, Guid ChildId);
