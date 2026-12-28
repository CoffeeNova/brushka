using Microsoft.Extensions.Options;

namespace Brushka.Web.Host.Configuration;

internal sealed class SessionKeysOptionsValidator : IValidateOptions<SessionKeysOptions>
{
    private const string VaultUriKey = $"{SessionKeysOptions.SectionName}:{nameof(SessionKeysOptions.VaultUri)}";
    private const string ClientIdKey =
        $"{SessionKeysOptions.SectionName}:{nameof(SessionKeysOptions.ManagedIdentityClientId)}";

    private readonly IHostEnvironment _environment;

    public SessionKeysOptionsValidator(IHostEnvironment environment)
    {
        _environment = environment;
    }

    public ValidateOptionsResult Validate(string? name, SessionKeysOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (!options.UsesKeyVault)
            return ValidateWithoutKeyVault(options);

        if (!HttpAddress.TryParse(options.VaultUri, out var vault) || !vault.IsHttps || !vault.IsOriginOnly)
            return ValidateOptionsResult.Fail($"{VaultUriKey} must be an https URL without a path.");

        return Guid.TryParseExact(options.ManagedIdentityClientId, "D", out _)
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail($"{ClientIdKey} is required with {VaultUriKey} and must be a GUID.");
    }

    private ValidateOptionsResult ValidateWithoutKeyVault(SessionKeysOptions options)
    {
        if (!string.IsNullOrWhiteSpace(options.ManagedIdentityClientId))
            return ValidateOptionsResult.Fail($"{VaultUriKey} is required with {ClientIdKey}.");

        return _environment.IsDevelopment()
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail($"{VaultUriKey} is required outside Development.");
    }
}
