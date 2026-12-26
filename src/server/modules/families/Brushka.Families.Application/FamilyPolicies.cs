using Brushka.Identity.Contracts.Parents;

namespace Brushka.Families.Application;

// See ADR-0014, Cross-module authorization policies.
public static class FamilyPolicies
{
    public const string ParentAccount = ParentPolicies.ParentAccount;
    public const string VerifiedParent = ParentPolicies.VerifiedParent;
}
