namespace Brushka.E2ETests.Support.Login;

internal static class TestAccounts
{
    public const string Password = "Maple7tree";

    public static string NewEmail() => $"e2e-{Guid.NewGuid():N}@example.com";
}
