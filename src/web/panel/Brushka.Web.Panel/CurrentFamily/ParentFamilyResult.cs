using Brushka.Shared.Contracts.Families;
using Brushka.Web.Panel.Api;

namespace Brushka.Web.Panel.CurrentFamily;

internal union ParentFamilyResult(FamilyResponse, NoFamilyYet, SessionLostError, ServiceUnavailableError);

internal sealed record NoFamilyYet;
