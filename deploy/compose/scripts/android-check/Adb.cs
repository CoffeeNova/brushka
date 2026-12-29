using System.Diagnostics;
using System.Globalization;

internal sealed class Adb
{
    public const string ChromePackage = "com.android.chrome";
    private const string ChromeSocket = "localabstract:chrome_devtools_remote";
    private static readonly TimeSpan CallTimeout = TimeSpan.FromMinutes(1);
    private readonly CheckFolder _folder;
    private readonly string _serial;

    public Adb(CheckFolder folder, string serial)
    {
        _folder = folder;
        _serial = serial;
    }

    public static async Task<IReadOnlyList<string>> OnlineDevices(
        CheckFolder folder,
        CancellationToken cancellationToken
    )
    {
        var output = await Execute(folder, ["devices"], cancellationToken);
        return
        [
            .. output
                .Split('\n')
                .Select(line => line.Trim().Split('\t'))
                .Where(columns => columns is [_, "device"])
                .Select(columns => columns[0]),
        ];
    }

    // adb can keep trying after a refusal, and nothing would name the phone in a later cleanup.
    public static async Task Connect(CheckFolder folder, string address, CancellationToken cancellationToken)
    {
        try
        {
            await RequireConnection(folder, address, cancellationToken);
        }
        catch
        {
            await Command.Capture(new ProcessStartInfo(folder.Adb, ["disconnect", address]), CancellationToken.None);
            throw;
        }
    }

    public Task Disconnect(CancellationToken cancellationToken) =>
        Execute(_folder, ["disconnect", _serial], cancellationToken);

    public Task<string> ReadHardwareId(CancellationToken cancellationToken) =>
        Shell("getprop ro.serialno", cancellationToken);

    public async Task<bool> IsConnected(CancellationToken cancellationToken)
    {
        var devices = await OnlineDevices(_folder, cancellationToken);
        return devices.Contains(_serial);
    }

    public async Task<string> Shell(string command, CancellationToken cancellationToken)
    {
        var output = await Run(["shell", command], cancellationToken);
        return output.Trim();
    }

    public Task<string> Run(string[] arguments, CancellationToken cancellationToken) =>
        Execute(_folder, ["-s", _serial, .. arguments], cancellationToken);

    public Task Reverse(int port, CancellationToken cancellationToken) =>
        Run(["reverse", $"tcp:{port}", $"tcp:{port}"], cancellationToken);

    public async Task RemoveReverse(int port, CancellationToken cancellationToken)
    {
        var list = await Run(["reverse", "--list"], cancellationToken);
        if (list.Contains($"tcp:{port} ", StringComparison.Ordinal))
            await Run(["reverse", "--remove", $"tcp:{port}"], cancellationToken);
    }

    // A free port of the PC: a desktop browser often uses 9222.
    public async Task<int> ForwardToChrome(CancellationToken cancellationToken)
    {
        var output = await Run(["forward", "tcp:0", ChromeSocket], cancellationToken);
        return int.Parse(output.Trim(), CultureInfo.InvariantCulture);
    }

    public Task ForwardToChrome(int port, CancellationToken cancellationToken) =>
        Run(["forward", $"tcp:{port}", ChromeSocket], cancellationToken);

    public async Task<bool> HasForward(int port, CancellationToken cancellationToken)
    {
        var list = await Run(["forward", "--list"], cancellationToken);
        return list.Contains($"{_serial} tcp:{port} ", StringComparison.Ordinal);
    }

    public async Task RemoveForward(int port, CancellationToken cancellationToken)
    {
        if (await HasForward(port, cancellationToken))
            await Run(["forward", "--remove", $"tcp:{port}"], cancellationToken);
    }

    public Task StartChrome(CancellationToken cancellationToken) =>
        Shell($"am start -n {ChromePackage}/com.google.android.apps.chrome.Main", cancellationToken);

    public async Task<bool> IsChromeRunning(CancellationToken cancellationToken)
    {
        // pidof exits with 1 when there is no process.
        var output = await Shell($"pidof {ChromePackage} || true", cancellationToken);
        return output.Length > 0;
    }

    // The exit code does not tell a failed connection in every version, so the list of devices decides.
    private static async Task RequireConnection(CheckFolder folder, string address, CancellationToken cancellationToken)
    {
        await Capture(folder, ["connect", address], cancellationToken);
        var devices = await OnlineDevices(folder, cancellationToken);
        if (!devices.Contains(address))
            throw new ScriptFailure(
                $"Cannot connect to {address}. Take the current address from the main Wireless debugging screen."
            );
    }

    private static Task<CommandResult> Capture(
        CheckFolder folder,
        string[] arguments,
        CancellationToken cancellationToken
    ) =>
        TimeLimit.Run(
            CallTimeout,
            "The device does not answer.",
            token => Command.Capture(new ProcessStartInfo(folder.Adb, arguments), token),
            cancellationToken
        );

    private static async Task<string> Execute(
        CheckFolder folder,
        string[] arguments,
        CancellationToken cancellationToken
    )
    {
        var result = await Capture(folder, arguments, cancellationToken);
        return result.ExitCode == 0
            ? result.Output
            : throw new ScriptFailure($"adb failed: {(result.Error + result.Output).Trim()}");
    }
}
