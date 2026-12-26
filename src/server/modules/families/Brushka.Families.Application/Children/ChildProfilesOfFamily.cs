using Ardalis.Specification;
using Brushka.Families.Application.Children.Models;
using Brushka.Families.Domain.Children;

namespace Brushka.Families.Application.Children;

internal sealed class ChildProfilesOfFamily : Specification<ChildProfile, ChildProfileModel>
{
    public ChildProfilesOfFamily(Guid familyId)
    {
        Query.Where(child => child.FamilyId == familyId);
        Query.OrderBy(child => child.CreatedAt).ThenBy(child => child.Id);
        Query.Select(child => new ChildProfileModel(child.Id, child.DisplayName, child.Avatar));
    }
}
