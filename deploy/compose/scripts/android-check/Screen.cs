using System.Globalization;
using System.Text.RegularExpressions;

internal sealed partial class Screen
{
    private const string AutomaticRotation = "accelerometer_rotation";
    private const string UserRotation = "user_rotation";
    private const string DumpFile = "/data/local/tmp/brushka-check.xml";
    private const string PictureFile = "/data/local/tmp/brushka-check.png";
    private const string NoValue = "null";
    private readonly Adb _adb;

    public Screen(Adb adb) => _adb = adb;

    // On a personal phone another app can be in front. Its content must not be read, and a touch must not reach it.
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

    // The top left corner of the page below the toolbar of Chrome.
    public async Task<PixelPoint> PageOrigin(CancellationToken cancellationToken)
    {
        await RequireChromeInFront(cancellationToken);
        var command = $"uiautomator dump {DumpFile} > /dev/null 2>&1; cat {DumpFile}; rm -f {DumpFile}";
        for (var attempt = 0; attempt < 5; attempt++)
        {
            // Chrome describes its page only after the first request, so the first answer can lack it.
            var layout = await _adb.Shell(command, cancellationToken);
            if (WebView().Match(layout) is { Success: true } match)
                return new PixelPoint(Number(match.Groups[1]), Number(match.Groups[2]));

            await Task.Delay(TimeSpan.FromSeconds(1), cancellationToken);
        }

        throw new ScriptFailure("Android does not report where the page is on the screen.");
    }

    public Task Tap(PixelPoint point, CancellationToken cancellationToken) =>
        _adb.Shell($"input tap {point.X} {point.Y}", cancellationToken);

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

    private static int Number(Group group) => int.Parse(group.Value, CultureInfo.InvariantCulture);

    [GeneratedRegex("""<node[^>]*class="android\.webkit\.WebView"[^>]*bounds="\[(\d+),(\d+)\]""")]
    private static partial Regex WebView();
}
