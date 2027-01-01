using Microsoft.Extensions.Configuration;

namespace Brushka.E2ETests.Support.Stack;

internal sealed record StackAddresses(Uri Authority, Uri Mailpit, Uri Api)
{
    public static StackAddresses Read(IConfiguration configuration) =>
        new(
            new Uri(configuration["E2E:IdentityProvider:Authority"] ?? "http://localhost:8080"),
            new Uri(configuration["E2E:Mailpit:BaseUrl"] ?? "http://localhost:8025"),
            new Uri(configuration["E2E:Api:BaseUrl"] ?? "http://localhost:5081")
        );
}
