using Brushka.BuildingBlocks.Infrastructure.Data;
using Brushka.BuildingBlocks.Infrastructure.Jobs;
using Brushka.Devices.Domain.Accounts;
using Brushka.Devices.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Brushka.Devices.Infrastructure.Accounts;

// Deletes across families by the age of the row (ADR-0014). One transaction per device under the lock of its reports
// (ADR-0022): a report may be bringing an account back, so a locked device waits for the next run.
internal sealed class RemovedAccountsCleanupJob : ICleanupJob
{
    private readonly DevicesDbContext _context;
    private readonly TimeProvider _time;

    public RemovedAccountsCleanupJob(DevicesDbContext context, TimeProvider time)
    {
        _context = context;
        _time = time;
    }

    public string Name => "devices-accounts";

    public async Task<CleanupJobResult> Run(CancellationToken cancellationToken)
    {
        var cutoff = _time.GetUtcNow() - DeviceAccount.RemovedRetention;
        var expired = _context.Set<DeviceAccount>().AcrossFamilies().Where(account => account.RemovedAt <= cutoff);
        var deviceIds = await expired.Select(account => account.DeviceId).Distinct().ToListAsync(cancellationToken);
        foreach (var deviceId in deviceIds)
            await DeleteUnlessLocked(expired, deviceId, cancellationToken);

        return new CleanupCompleted();
    }

    private async Task DeleteUnlessLocked(
        IQueryable<DeviceAccount> expired,
        Guid deviceId,
        CancellationToken cancellationToken
    )
    {
        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
        if (!await _context.TryAcquireTransactionLock(DeviceAccountsLockKey.For(deviceId), cancellationToken))
            return;

        await expired.Where(account => account.DeviceId == deviceId).ExecuteDeleteAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }
}
