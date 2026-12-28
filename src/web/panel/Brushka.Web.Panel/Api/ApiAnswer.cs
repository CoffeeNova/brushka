using System.Net;

namespace Brushka.Web.Panel.Api;

internal union ApiAnswer<T>(ApiContent<T>, SessionLostError, ServiceUnavailableError, RequestRefusedError);

internal sealed record ApiContent<T>(T Value);

internal sealed record SessionLostError;

internal sealed record ServiceUnavailableError;

internal sealed record RequestRefusedError(HttpStatusCode Status, string? ProblemType);
