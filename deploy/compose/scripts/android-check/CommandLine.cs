internal closed record Invocation;

internal sealed record InstallInvocation(bool LicenseAccepted) : Invocation;

internal sealed record StatusInvocation : Invocation;

internal sealed record RemoveInvocation : Invocation;

internal static class CommandLine
{
    public const string AcceptLicense = "--accept-android-sdk-license";

    public const string Usage = $"""
        Usage: dotnet run ../deploy/compose/scripts/android-check.cs -- <command>

          install {AcceptLicense}
                                     Download the emulator, its system image, and the page tool. Run it again to
                                     add what is missing.
          status                     Show what is installed and the running check.
          remove                     Run down, then delete everything that install created.
        """;

    public static Invocation? Parse(string[] args) =>
        args switch
        {
            ["install"] => new InstallInvocation(LicenseAccepted: false),
            ["install", AcceptLicense] => new InstallInvocation(LicenseAccepted: true),
            ["status"] => new StatusInvocation(),
            ["remove"] => new RemoveInvocation(),
            _ => null,
        };
}
