using Brushka.Server.E2ETests.Parents;

namespace Brushka.Server.E2ETests.Scenarios;

internal sealed record FamilyOwner(ParentSession Parent, Guid FamilyId);
