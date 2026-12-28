namespace Brushka.Web.Panel.Session;

internal closed record SessionStatus;

internal sealed record SessionStarting : SessionStatus;

internal sealed record SignedOut : SessionStatus;

internal sealed record SessionEnded : SessionStatus;

internal sealed record ServiceUnavailable : SessionStatus;

internal sealed record SignedIn(string? Name) : SessionStatus;
