internal sealed class Screen
{
    private const string AutomaticRotation = "accelerometer_rotation";
    private const string UserRotation = "user_rotation";
    private const string PictureFile = "/data/local/tmp/brushka-check.png";
    private const string NoValue = "null";
    private readonly Adb _adb;

    public Screen(Adb adb) => _adb = adb;

    public async Task RequireChromeInFront(CancellationToken cancellationToken)
    {
        var focus = await _adb.Shell("dumpsys window | grep mCurrentFocus || true", cancellationToken);
        if (!focus.Contains($"{Adb.ChromePackage}/", StringComparison.Ordinal))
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
        for (var attempt = 0; attempt < 5; attempt++)
        {
            await WriteSetting(AutomaticRotation, rotation.Automatic, cancellationToken);
            await WriteSetting(UserRotation, rotation.User, cancellationToken);
            await Task.Delay(TimeSpan.FromMilliseconds(500), cancellationToken);
            if (await ReadRotation(cancellationToken) == rotation)
                return;
        }

        throw new ScriptFailure("The device does not keep the rotation setting.");
    }

    public async Task Capture(string file, CancellationToken cancellationToken)
    {
        await _adb.Shell($"screencap -p {PictureFile}", cancellationToken);
        await _adb.Run(["pull", PictureFile, file], cancellationToken);
        await _adb.Shell($"rm -f {PictureFile}", cancellationToken);
    }

    private Task<string> ReadSetting(string name, CancellationToken cancellationToken) =>
        _adb.Shell($"settings get system {name}", cancellationToken);

    private async Task WriteSetting(string name, string value, CancellationToken cancellationToken) =>
        await _adb.Shell(
            value == NoValue ? $"settings delete system {name}" : $"settings put system {name} {value}",
            cancellationToken
        );
}
