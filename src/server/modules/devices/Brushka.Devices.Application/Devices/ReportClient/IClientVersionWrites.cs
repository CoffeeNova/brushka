using Brushka.Devices.Domain.Devices;

namespace Brushka.Devices.Application.Devices.ReportClient;

public interface IClientVersionWrites
{
    // Both columns are written even when unchanged, so concurrent reports keep the last pair.
    void MarkPairWritten(Device device);
}
