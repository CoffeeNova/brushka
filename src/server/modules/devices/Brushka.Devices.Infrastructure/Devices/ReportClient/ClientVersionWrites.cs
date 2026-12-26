using Brushka.Devices.Application.Devices.ReportClient;
using Brushka.Devices.Domain.Devices;
using Brushka.Devices.Infrastructure.Data;

namespace Brushka.Devices.Infrastructure.Devices.ReportClient;

internal sealed class ClientVersionWrites : IClientVersionWrites
{
    private readonly DevicesDbContext _context;

    public ClientVersionWrites(DevicesDbContext context)
    {
        _context = context;
    }

    public void MarkPairWritten(Device device)
    {
        ArgumentNullException.ThrowIfNull(device);
        var entry = _context.Entry(device);
        entry.Property(item => item.OsVersion).IsModified = true;
        entry.Property(item => item.ClientVersion).IsModified = true;
    }
}
