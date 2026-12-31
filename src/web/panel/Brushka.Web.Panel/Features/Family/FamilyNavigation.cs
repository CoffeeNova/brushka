using Brushka.Web.Panel.Addresses;
using Microsoft.AspNetCore.Components;

namespace Brushka.Web.Panel.Features.Family;

internal static class FamilyNavigation
{
    extension(NavigationManager navigation)
    {
        public void ReplaceWithFamily() =>
            navigation.NavigateTo(ScreenAddresses.Family, new NavigationOptions { ReplaceHistoryEntry = true });
    }
}
