using Brushka.Shared.Contracts.Usage;

namespace Brushka.Web.Panel.Features.Rules;

internal interface IDurationText
{
    string Limit(int? minutes);

    string Used(long seconds);

    string Left(DeviceStatusResponse device);
}
