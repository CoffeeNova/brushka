using Brushka.Families.Application.Families.Models;
using Brushka.Shared.Contracts.Families;
using Riok.Mapperly.Abstractions;

namespace Brushka.Families.Api.Families;

[Mapper]
internal static partial class FamilyResponseMapper
{
    public static partial FamilySummaryResponse ToResponse(FamilySummaryModel model);

    public static partial FamilyResponse ToResponse(FamilyModel model);
}
