internal sealed class Screen
{
    private const string AutomaticRotation = "accelerometer_rotation";
    private const string UserRotation = "user_rotation";
    private const string PictureFile = "/data/local/tmp/brushka-check.png";
    private const string NoValue = "null";
    private const string InFront = "front";
    private static readonly TimeSpan RotationTimeout = TimeSpan.FromSeconds(20);
    private readonly Adb _adb;

    public Screen(Adb adb) => _adb = adb;

    public async Task RequireChromeInFront(CancellationToken cancellationToken)
    {
        // The device decides, so that the name of another app never leaves it.
        var command =
            $"dumpsys window | grep mCurrentFocus | grep -qF '{Adb.ChromePackage}/' && echo {InFront} || true";
        if (await _adb.Shell(command, cancellationToken) != InFront)
            throw new ScriptFailure("Chrome is not in front on the device.");
    }

    public async Task<bool> IsKeyboardOpen(CancellationToken cancellationToken)
    {
        var state = await _adb.Shell("dumpsys input_method | grep mInputShown || true", cancellationToken);
        return state.Contains("mInputShown=true", StringComparison.Ordinal);
    }

    public async Task<ScreenRotation> ReadRotation(CancellationToken cancellationToken) =>
        new(
            await ReadSetting(AutomaticRotation, cancellationToken),
            await ReadSetting(UserRotation, cancellationToken)
        );

    // Android sometimes ignores the first change, so the values are read back.
    public async Task SetRotation(ScreenRotation rotation, CancellationToken cancellationToken)
    {
        var kept = await Poll.Until(
            RotationTimeout,
            TimeSpan.Zero,
            token => TrySetRotation(rotation, token),
            cancellationToken
        );
        if (!kept)
            throw new ScriptFailure("The device does not keep the rotation setting.");
    }

    public async Task Capture(string file, CancellationToken cancellationToken)
    {
        await _adb.Shell($"screencap -p {PictureFile}", cancellationToken);
        await _adb.Run(["pull", PictureFile, file], cancellationToken);
        await _adb.Shell($"rm -f {PictureFile}", cancellationToken);
    }

    private async Task<bool> TrySetRotation(ScreenRotation rotation, CancellationToken cancellationToken)
    {
        await WriteSetting(AutomaticRotation, rotation.Automatic, cancellationToken);
        await WriteSetting(UserRotation, rotation.User, cancellationToken);
        await Task.Delay(TimeSpan.FromMilliseconds(500), cancellationToken);
        return await ReadRotation(cancellationToken) == rotation;
    }

    private Task<string> ReadSetting(string name, CancellationToken cancellationToken) =>
        _adb.Shell($"settings get system {name}", cancellationToken);

    private async Task WriteSetting(string name, string value, CancellationToken cancellationToken) =>
        await _adb.Shell(
            value == NoValue ? $"settings delete system {name}" : $"settings put system {name} {value}",
            cancellationToken
        );
}
