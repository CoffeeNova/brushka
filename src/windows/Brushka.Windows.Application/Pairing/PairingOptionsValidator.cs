using Brushka.Windows.Application.Server;
using Microsoft.Extensions.Options;

namespace Brushka.Windows.Application.Pairing;

internal sealed class PairingOptionsValidator : IValidateOptions<PairingOptions>
{
    private const string Key = $"{PairingOptions.SectionName}:{nameof(PairingOptions.ConfirmationPage)}";

    private readonly ServerAddressPolicy _policy;

    public PairingOptionsValidator(ServerAddressPolicy policy)
    {
        _policy = policy;
    }

    public ValidateOptionsResult Validate(string? name, PairingOptions options)
    {
        var problem = AddressRules.FindProblem(Key, options.ConfirmationPage, _policy);
        return problem is null ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(problem);
    }
}
