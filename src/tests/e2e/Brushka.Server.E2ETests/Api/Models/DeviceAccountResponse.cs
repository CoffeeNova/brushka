namespace Brushka.Server.E2ETests.Api.Models;

internal sealed record DeviceAccountResponse(Guid Id, string? DisplayName, bool IsAdmin, Guid? ChildId);
