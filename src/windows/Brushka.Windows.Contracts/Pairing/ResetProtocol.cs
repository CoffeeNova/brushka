namespace Brushka.Windows.Contracts.Pairing;

public static class ResetProtocol
{
    // Only administrators can create a pipe with this prefix, so nobody else can take the name.
    public const string PipeName = @"ProtectedPrefix\Administrators\Brushka.Pairing";

    public const string ResetArgument = "--reset-pairing";

    public static readonly TimeSpan TimeLimit = TimeSpan.FromSeconds(10);
}
