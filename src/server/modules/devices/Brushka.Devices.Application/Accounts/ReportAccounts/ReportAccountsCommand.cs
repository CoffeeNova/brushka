using Brushka.BuildingBlocks.Contracts.Errors;
using Brushka.Devices.Domain.Accounts;
using Mediator;

namespace Brushka.Devices.Application.Accounts.ReportAccounts;

public sealed record ReportAccountsCommand(IReadOnlyList<AccountReport> Accounts) : ICommand<ReportAccountsResult>
{
    // The accounts identify people: they must never reach a log.
    public override string ToString() => nameof(ReportAccountsCommand);
}

public sealed record AccountsReported(int Reported, int Added, int Removed, int Evicted);

public union ReportAccountsResult(AccountsReported, ValidationError, NotFoundError);
