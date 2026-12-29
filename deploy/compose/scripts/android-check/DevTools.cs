using System.Net.WebSockets;
using System.Text;
using System.Text.Json.Nodes;

internal sealed record OwnTab(string TargetId, string? ContextId);

internal enum TabKind
{
    Normal,
    Isolated,
}

// The debugging port of Chrome reaches every tab of the device. This class can only open a tab, and run a script in
// it or close it by its ID; it has no way to list tabs.
internal sealed class DevTools
{
    private const string NoAnswer = "Chrome on the device does not answer.";
    private static readonly TimeSpan ReadyTimeout = TimeSpan.FromSeconds(90);
    private static readonly TimeSpan CallTimeout = TimeSpan.FromSeconds(30);
    private readonly int _port;

    public DevTools(int port) => _port = port;

    public string BrowserAddress => $"ws://127.0.0.1:{_port}/devtools/browser/";

    public async Task<Version> WaitUntilReady(CancellationToken cancellationToken)
    {
        using var http = LocalHttp.Create($"http://127.0.0.1:{_port}");
        http.Timeout = TimeSpan.FromSeconds(5);
        var address = new Uri("/json/version", UriKind.Relative);
        var second = TimeSpan.FromSeconds(1);
        if (!await Poll.Until(ReadyTimeout, second, token => http.IsReady(address, token), cancellationToken))
            throw new ScriptFailure(NoAnswer);

        var reply = await http.Send(HttpMethod.Get, address.OriginalString, null, cancellationToken);
        return new Version(reply.Require("Asking Chrome for its version").Text("Browser").Split('/')[1]);
    }

    // Takes no token: after Ctrl+C the ID of the new tab still has to arrive, or nothing could close the tab.
    public Task<OwnTab> OpenTab(string url, TabKind kind) =>
        TimeLimit.Run(CallTimeout, NoAnswer, token => CreateTab(url, kind, token), CancellationToken.None);

    public Task CloseTab(string targetId, string? contextId, CancellationToken cancellationToken) =>
        TimeLimit.Run(CallTimeout, NoAnswer, token => RemoveTab(targetId, contextId, token), cancellationToken);

    public Task RunScript(string targetId, string function, CancellationToken cancellationToken) =>
        TimeLimit.Run(CallTimeout, NoAnswer, token => Evaluate(targetId, function, token), cancellationToken);

    private async Task<OwnTab> CreateTab(string url, TabKind kind, CancellationToken cancellationToken)
    {
        using var socket = await Connect(cancellationToken);
        var parameters = new JsonObject { ["url"] = url };
        string? contextId = null;
        if (kind == TabKind.Isolated)
        {
            var context = await Call(socket, Request("Target.createBrowserContext", []), cancellationToken);
            contextId = Result(context).Text("browserContextId");
            parameters["browserContextId"] = contextId;
        }

        var target = await Call(socket, Request("Target.createTarget", parameters), cancellationToken);
        return new OwnTab(Result(target).Text("targetId"), contextId);
    }

    private async Task RemoveTab(string targetId, string? contextId, CancellationToken cancellationToken)
    {
        using var socket = await Connect(cancellationToken);
        var target = new JsonObject { ["targetId"] = targetId };
        RequireGone(await Call(socket, Request("Target.closeTarget", target), cancellationToken));
        if (contextId is null)
            return;

        var context = new JsonObject { ["browserContextId"] = contextId };
        var dispose = Request("Target.disposeBrowserContext", context);
        RequireGone(await Call(socket, dispose, cancellationToken));
    }

    // The session ends with the connection.
    private async Task<JsonObject> Evaluate(string targetId, string function, CancellationToken cancellationToken)
    {
        using var socket = await Connect(cancellationToken);
        var target = new JsonObject { ["targetId"] = targetId, ["flatten"] = true };
        var attach = Request("Target.attachToTarget", target);
        var session = Result(await Call(socket, attach, cancellationToken));
        var script = new JsonObject { ["expression"] = $"({function})()" };
        var evaluate = Request("Runtime.evaluate", script, session.Text("sessionId"));
        return Result(await Call(socket, evaluate, cancellationToken));
    }

    private async Task<ClientWebSocket> Connect(CancellationToken cancellationToken)
    {
        var socket = new ClientWebSocket();
        try
        {
            await socket.ConnectAsync(new Uri(BrowserAddress), cancellationToken);
            return socket;
        }
        catch
        {
            socket.Dispose();
            throw;
        }
    }

    private static JsonObject Request(string method, JsonObject parameters, string? sessionId = null)
    {
        var request = new JsonObject
        {
            ["id"] = Random.Shared.Next(1, int.MaxValue),
            ["method"] = method,
            ["params"] = parameters,
        };
        if (sessionId is not null)
            request["sessionId"] = sessionId;

        return request;
    }

    private static async Task<JsonObject> Call(
        ClientWebSocket socket,
        JsonObject request,
        CancellationToken cancellationToken
    )
    {
        var id = request["id"]!.GetValue<int>();
        var bytes = Encoding.UTF8.GetBytes(request.ToJsonString());
        await socket.SendAsync(bytes, WebSocketMessageType.Text, endOfMessage: true, cancellationToken);
        while (true)
        {
            // Events can arrive before the answer.
            var message = await Receive(socket, cancellationToken);
            if (message["id"]?.GetValue<int>() == id)
                return message;
        }
    }

    private static async Task<JsonObject> Receive(ClientWebSocket socket, CancellationToken cancellationToken)
    {
        using var content = new MemoryStream();
        var buffer = new byte[16 * 1024];
        while (true)
        {
            var part = await socket.ReceiveAsync(buffer, cancellationToken);
            if (part.MessageType == WebSocketMessageType.Close)
                throw new ScriptFailure("Chrome closed the debugging connection.");

            content.Write(buffer, 0, part.Count);
            if (part.EndOfMessage)
                return JsonNode.Parse(content.ToArray())!.AsObject();
        }
    }

    private static JsonObject Result(JsonObject message) =>
        message["result"]?.AsObject() ?? throw new ScriptFailure($"Chrome refused a command: {ErrorText(message)}");

    // Already closed by hand, or Chrome was started again.
    private static void RequireGone(JsonObject message)
    {
        var error = ErrorText(message);
        var isGone =
            error.Contains("No target with given id", StringComparison.Ordinal)
            || error.Contains("Failed to find context", StringComparison.Ordinal);
        if (!isGone)
            Result(message);
    }

    private static string ErrorText(JsonObject message) =>
        message["error"]?["message"]?.GetValue<string>() ?? string.Empty;
}
