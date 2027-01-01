# How a command saves to the database

This guide follows one request, `PUT /api/v1/devices/me/client`, from the endpoint to the SQL `UPDATE`.

**In short:** most handlers do not save. They change tracked entities, and `TransactionBehavior` calls `SaveChanges` after the handler returns a successful result. The handler in this guide is an exception: two writes of one device can race, so it commits itself through `IModuleCommits` and repeats after a conflict. The path from `UnitOfWork.SaveChanges` to the database is the same for both.

## Flow

```
PUT /api/v1/devices/me/client
|
v
DeviceEndpoints.Report
|  mediator.Send(ReportClientCommand)
v
LoggingBehavior                                  (outer pipeline layer)
v
TransactionBehavior
|
|  (1) await next()  ---------->  ReportClientHandler.Handle
|                                 |  CommitAttempts.Run: up to 3 attempts of
|                                 |
|                                 |- _devices.GetById(deviceId)
|                                 |     ==> SELECT ... WHERE id = @id
|                                 |         AND family_id IN (caller's families)
|                                 |     the entity is now tracked by EF
|                                 |
|                                 |- device.ReportClient(osVersion, clientVersion)
|                                 |     validates and changes the object in memory
|                                 |
|                                 |- _versionWrites.MarkPairWritten(device)
|                                 |     OsVersion, ClientVersion: IsModified = true
|                                 |
|                                 |- _commits.Commit()    ==> UnitOfWork.SaveChanges, see below
|                                 |     ConflictError --> next attempt, reads the device again
|                                 |     third conflict --> InvalidOperationException, 500
|                                 |
|                                 '- return DeviceModel    <-- already written
|
|  (2) is the result an IError? (ValidationError, NotFoundError)
|        yes --> return, SaveChanges is NOT called
|        no  --v
|
|  (3) unitOfWork.SaveChanges()
|        the unit of work is keyed by the command's assembly name
|        nothing is left to save here; for most commands this is the call that writes
v
204 No Content

UnitOfWork<DevicesDbContext>.SaveChanges         (called by _commits.Commit)
|
|- a. collect domain events from tracked aggregates     (none here)
|- b. _outbox.Add(events)                               (nothing here)
|
|- c. context.SaveChangesAsync()
|      |
|      v  ModuleDbContext.SaveChangesAsync (override)
|      |- ValidateWrites(): DetectChanges + FamilyWriteGuard.Validate
|      '- base.SaveChangesAsync()
|           |- interceptor FamilyWriteGuard    foreign family -> exception
|           |- interceptor AuditInterceptor    UpdatedAt = now
|           '- ==> UPDATE devices.devices
|                  SET os_version, client_version, updated_at
|                  WHERE id = @id AND family_id = @original_family_id
|                        AND xmin = @original_xmin
|                  <-- the data reaches the database here
|
|- d. ClearDomainEvents()
|- e. CommitTransaction()          (no-op here: no explicit transaction)
'- f. publish domain events, then deliver outbox messages   (nothing here)
```

## Code map

| Step | File |
|---|---|
| Endpoint | [DeviceEndpoints.cs](../../src/server/modules/devices/Brushka.Devices.Api/Devices/DeviceEndpoints.cs) |
| Pipeline registration | [HostBootstrap.cs](../../src/server/host/Brushka.Host/Bootstrap/HostBootstrap.cs) |
| Where `SaveChanges` is called for most commands | [TransactionBehavior.cs](../../src/server/building-blocks/Brushka.BuildingBlocks.Application/Behaviors/TransactionBehavior.cs) |
| Handler | [ReportClientHandler.cs](../../src/server/modules/devices/Brushka.Devices.Application/Devices/ReportClient/ReportClientHandler.cs) |
| Repeat after a conflict | [CommitAttempts.cs](../../src/server/building-blocks/Brushka.BuildingBlocks.Application/Data/CommitAttempts.cs) |
| Commit that returns a conflict | [ModuleCommits.cs](../../src/server/building-blocks/Brushka.BuildingBlocks.Infrastructure/Data/ModuleCommits.cs) |
| Repository | [EfRepository.cs](../../src/server/building-blocks/Brushka.BuildingBlocks.Infrastructure/Data/EfRepository.cs) |
| Forced column writes | [ClientVersionWrites.cs](../../src/server/modules/devices/Brushka.Devices.Infrastructure/Devices/ReportClient/ClientVersionWrites.cs) |
| Unit of work | [UnitOfWork.cs](../../src/server/building-blocks/Brushka.BuildingBlocks.Infrastructure/Data/UnitOfWork.cs) |
| Family checks around the save | [ModuleDbContext.cs](../../src/server/building-blocks/Brushka.BuildingBlocks.Infrastructure/Data/ModuleDbContext.cs), [FamilyWriteGuard.cs](../../src/server/building-blocks/Brushka.BuildingBlocks.Infrastructure/Data/FamilyWriteGuard.cs) |
| Timestamps | [AuditInterceptor.cs](../../src/server/building-blocks/Brushka.BuildingBlocks.Infrastructure/Data/AuditInterceptor.cs) |

## Things that are easy to miss

- **Repositories never save.** They read, `Add`, and `Remove`.
- **Only commands are saved.** `TransactionBehavior` applies to commands, not to queries.
- **`TransactionBehavior` does not open a transaction.** In this flow the single `UPDATE` is atomic on its own. `ModuleDbContext` opens a transaction only when it has to verify the stored family of an aggregate root in the database (changes to owned entities).
- **Why `MarkPairWritten`.** Without it, EF writes only the columns that changed. A report equal to the values it read would then write nothing, meet no conflict, and lose against an overlapping older report. With it, the `UPDATE` also runs, and moves `updated_at`, when the values did not change.
- **Concurrency.** `family_id` and the row version `xmin` are concurrency tokens. PostgreSQL changes `xmin` with every write of the row. If no row matches, EF throws `DbUpdateConcurrencyException`, and `IModuleCommits` returns it as `ConflictError`.

## Other ways to save

- `IModuleCommits.Commit`, used by this endpoint, for code that handles a lost race itself. It calls the same unit of work, returns `ConflictError` for a concurrency conflict or a listed unique index, and clears the change tracker after any failure.
- `IUnitOfWork.SaveChanges` called directly, for example by an integration event handler, or by `SyncDeviceHandler`, which must save its usage before Devices stores the sync time ([ADR-0010](decisions/0010-offline-first-sync.md)).

The rules behind this design are in [ADR-0014](decisions/0014-clean-architecture-modules.md) (layers and family isolation) and [ADR-0031](decisions/0031-transactional-outbox.md) (outbox and domain events).
