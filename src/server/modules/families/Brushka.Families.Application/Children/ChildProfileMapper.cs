using Brushka.Families.Application.Children.Models;
using Brushka.Families.Domain.Children;
using Riok.Mapperly.Abstractions;

namespace Brushka.Families.Application.Children;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
internal static partial class ChildProfileMapper
{
    public static partial ChildProfileModel ToModel(ChildProfile child);
}
