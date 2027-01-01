namespace Brushka.Web.Panel.Features.Rules;

internal interface IDayNames
{
    string Full(DayOfWeek day);

    string Short(DayOfWeek day);
}
