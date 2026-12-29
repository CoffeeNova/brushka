using Brushka.Web.Panel.Api;

namespace Brushka.Web.Panel.UnitTests.Api;

internal static class ApiRequests
{
    public static ApiRequest Matching(HttpMethod method, string address, string operation) =>
        Arg.Is<ApiRequest>(request =>
            request.Method == method && request.Uri.OriginalString == address && request.Operation == operation
        );
}
