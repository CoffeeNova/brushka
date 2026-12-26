namespace Brushka.Policies.Domain.Limits;

public sealed record PolicyUnchanged;

public union PolicyChangeResult(ChildPolicyVersion, PolicyUnchanged);
