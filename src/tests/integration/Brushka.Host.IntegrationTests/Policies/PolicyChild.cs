using Brushka.Host.IntegrationTests.Identity;

namespace Brushka.Host.IntegrationTests.Policies;

internal sealed record PolicyChild(TestParent Owner, Guid FamilyId, Guid ChildId);
