namespace Brushka.Web.Panel.Features.Family;

internal interface ITimeZones
{
    string LocalId { get; }

    IReadOnlyList<TimeZoneChoice> List();
}
