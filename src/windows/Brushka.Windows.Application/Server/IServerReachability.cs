namespace Brushka.Windows.Application.Server;

public interface IServerReachability
{
    Task<ServerReachabilityResult> Check(CancellationToken cancellationToken);
}

public sealed record ServerReachable(int StatusCode, TimeSpan Elapsed);

public enum ServerUnreachableReason
{
    Timeout,
    ConnectionFailed,
    UnexpectedStatus,
}

public sealed record ServerUnreachableError(ServerUnreachableReason Reason, int? StatusCode);

public union ServerReachabilityResult(ServerReachable, ServerUnreachableError);
