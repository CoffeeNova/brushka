using Microsoft.Extensions.Options;

namespace Brushka.Windows.Application.Server;

// Rules: ADR-0029, decision 3.
internal sealed class ServerOptionsValidator : IValidateOptions<ServerOptions>
{
    private const string Key = $"{ServerOptions.SectionName}:{nameof(ServerOptions.BaseUrl)}";

    private readonly ServerAddressPolicy _policy;

    public ServerOptionsValidator(ServerAddressPolicy policy)
    {
        _policy = policy;
    }

    public ValidateOptionsResult Validate(string? name, ServerOptions options)
    {
        var problem = AddressRules.FindProblem(Key, options.BaseUrl, _policy) ?? FindPathProblem(options.BaseUrl!);
        return problem is null ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(problem);
    }

    private static string? FindPathProblem(string value) =>
        new Uri(value, UriKind.Absolute).AbsolutePath == "/"
            ? null
            : AddressRules.Message(Key, "must be an origin without a path");
}
