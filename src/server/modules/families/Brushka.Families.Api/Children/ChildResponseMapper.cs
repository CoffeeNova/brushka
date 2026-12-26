using Brushka.Families.Application.Children.Models;
using Brushka.Shared.Contracts.Families;
using Riok.Mapperly.Abstractions;

namespace Brushka.Families.Api.Children;

[Mapper]
internal static partial class ChildResponseMapper
{
    public static partial ChildProfileResponse ToResponse(ChildProfileModel model);
}
