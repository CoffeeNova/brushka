using System.Text.RegularExpressions;

internal closed record Invocation;

internal sealed record InstallInvocation(bool LicenseAccepted) : Invocation;

internal sealed record UpInvocation(string? Phone) : Invocation;

internal sealed record PageInvocation(string Command, IReadOnlyList<string> Arguments) : Invocation;

internal sealed record TapInvocation(string Selector) : Invocation;

internal sealed record VisibleInvocation(string Selector) : Invocation;

internal sealed record RotateInvocation(Orientation Orientation) : Invocation;

internal sealed record ScreenshotInvocation(string Name) : Invocation;

internal sealed record StatusInvocation : Invocation;

internal sealed record DownInvocation(string? Phone) : Invocation;

internal sealed record RemoveInvocation : Invocation;

internal enum Orientation
{
    Portrait,
    Landscape,
}

internal static partial class CommandLine
{
    public const string AcceptLicense = "--accept-android-sdk-license";

    public const string Usage = $"""
        Usage: dotnet run ../deploy/compose/scripts/android-check.cs -- <command>

          install {AcceptLicense}
                                     Download the emulator, its system image, and the page tool. Run it again to
                                     add what is missing.
          up                         Start the emulator and open the panel in a new tab.
          up --phone <address:port>  Do the same on a paired phone, in an incognito tab.
          page <command> [arguments] Run a command of the page tool on that tab, without a page ID.
          tap <css selector>         Touch an element. Waits up to 10 seconds for it, and fails when it is
                                     hidden, covered, or outside the screen.
          visible <css selector>     Say whether an element is completely visible.
          rotate portrait|landscape  Turn the screen.
          screenshot <name>          Save a picture: the whole screen of the emulator, the page of a phone.
          status                     Show what is installed and the running check.
          down                       Close and stop everything the up command started.
          down --phone <address:port>
                                     The same when the address of the phone has changed since the up command.
          remove                     Run down, then delete everything that install created.
        """;

    public static Invocation? Parse(string[] args) =>
        args switch
        {
            ["install"] => new InstallInvocation(LicenseAccepted: false),
            ["install", AcceptLicense] => new InstallInvocation(LicenseAccepted: true),
            ["up"] => new UpInvocation(Phone: null),
            ["up", "--phone", var address] when Address().IsMatch(address) => new UpInvocation(address),
            ["page", var command, .. var arguments] => new PageInvocation(command, arguments),
            ["tap", var selector] => new TapInvocation(selector),
            ["visible", var selector] => new VisibleInvocation(selector),
            ["rotate", "portrait"] => new RotateInvocation(Orientation.Portrait),
            ["rotate", "landscape"] => new RotateInvocation(Orientation.Landscape),
            ["screenshot", var name] when FileName().IsMatch(name) => new ScreenshotInvocation(name),
            ["status"] => new StatusInvocation(),
            ["down"] => new DownInvocation(Phone: null),
            ["down", "--phone", var address] when Address().IsMatch(address) => new DownInvocation(address),
            ["remove"] => new RemoveInvocation(),
            _ => null,
        };

    [GeneratedRegex(@"^[A-Za-z0-9.-]+:[0-9]+\z")]
    private static partial Regex Address();

    [GeneratedRegex(@"^[A-Za-z0-9-]+\z")]
    private static partial Regex FileName();
}
