using System.Globalization;

internal sealed class VirtualPhone
{
    public const string Name = "brushka";

    private const string Target = "android-37.2";
    private const string Tag = "google_apis_playstore";

    // The panel needs WebAssembly exception handling, which Chrome 133 of the Android 16 image does not have.
    public const string Image = $"system-images/{Target}/{Tag}/x86_64";

    // Software graphics: with the graphics card of the PC the emulator started slowly and then exited by itself.
    // 4 GB: with 2 GB Android kills the page processes of Chrome.
    private const string Config = $"""
        AvdId={Name}
        PlayStore.enabled=true
        abi.type=x86_64
        avd.ini.displayname=Brushka
        avd.ini.encoding=UTF-8
        disk.dataPartition.size=6G
        hw.cpu.arch=x86_64
        hw.cpu.ncore=4
        hw.gpu.enabled=yes
        hw.gpu.mode=software
        hw.keyboard=no
        hw.lcd.density=420
        hw.lcd.height=2400
        hw.lcd.width=1080
        hw.mainKeys=no
        hw.ramSize=4096
        image.sysdir.1={Image}/
        tag.id={Tag}
        target={Target}
        vm.heapSize=228
        """;

    private const double SettledLoad = 3;
    private static readonly TimeSpan StartTimeout = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan SettleTimeout = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan StopTimeout = TimeSpan.FromMinutes(1);
    private readonly CheckFolder _folder;

    public VirtualPhone(CheckFolder folder) => _folder = folder;

    private string DataFolder => Path.Combine(_folder.AvdHome, $"{Name}.avd");

    private string ProgramFolder => Path.GetDirectoryName(_folder.Emulator)!;

    public static string ImageFile(CheckFolder folder) => Path.Combine(folder.Sdk, Image, "system.img");

    public static string PointerFile(CheckFolder folder) => Path.Combine(folder.AvdHome, $"{Name}.ini");

    // The pointer file goes last: it marks the virtual phone as complete.
    public async Task Create(CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(DataFolder);
        await File.WriteAllTextAsync(Path.Combine(DataFolder, "config.ini"), Config, cancellationToken);
        var pointer = $"""
            avd.ini.encoding=UTF-8
            path={DataFolder}
            path.rel=avd/{Name}.avd
            target={Target}
            """;
        await File.WriteAllTextAsync(PointerFile(_folder), pointer, cancellationToken);
    }

    public bool IsRunning() => OwnProcesses.Exist(ProgramFolder);

    public async Task<string> Start(CancellationToken cancellationToken)
    {
        var startInfo = _folder.StartAndroidCli("emulator", "start", "--headless", Name);
        var log = Path.Combine(_folder.Root, "emulator-start.log");
        using var process = DetachedProcess.Start(startInfo, log);
        var failure = $"The emulator did not start. See {log}.";
        try
        {
            await TimeLimit.Run(StartTimeout, failure, process.WaitForExitAsync, cancellationToken);
        }
        finally
        {
            // After a timeout or Ctrl+C the tool would go on waiting for the emulator.
            if (!process.HasExited)
                process.Kill();
        }

        return await FindSerial(cancellationToken) ?? throw new ScriptFailure(failure);
    }

    // Right after a cold start Android is busy for minutes, and Chrome does not answer in time.
    public static async Task WaitUntilSettled(Adb adb, CancellationToken cancellationToken)
    {
        var delay = TimeSpan.FromSeconds(3);
        if (!await Poll.Until(SettleTimeout, delay, token => IsSettled(adb, token), cancellationToken))
            Console.WriteLine("The emulator is still busy. The check can be slow.");
    }

    // The emulator cannot save its state while Chrome runs, and Chrome keeps the sign-in of the panel.
    public static async Task ClearChrome(Adb adb, CancellationToken cancellationToken)
    {
        await adb.Shell($"am force-stop {Adb.ChromePackage}", cancellationToken);
        await adb.Shell($"pm clear {Adb.ChromePackage}", cancellationToken);
        await adb.Shell("input keyevent 3", cancellationToken);
        await Task.Delay(TimeSpan.FromSeconds(3), cancellationToken);
    }

    // A broken adb must not keep the emulator running, so its processes are ended also when the orderly stop fails.
    public async Task Stop(CancellationToken cancellationToken)
    {
        await CleanupStep.Run("orderly stop", () => StopOrderly(cancellationToken), cancellationToken);
        await OwnProcesses.Kill(ProgramFolder, cancellationToken);
    }

    private static async Task<bool> IsSettled(Adb adb, CancellationToken cancellationToken)
    {
        var load = await adb.Shell("cat /proc/loadavg", cancellationToken);
        return double.Parse(load.Split(' ')[0], CultureInfo.InvariantCulture) < SettledLoad;
    }

    // The stop saves the state of the emulator, which makes the next start fast.
    private async Task StopOrderly(CancellationToken cancellationToken)
    {
        if (await FindSerial(cancellationToken) is not null)
            await TimeLimit.Run(
                StopTimeout,
                "The emulator command line does not answer.",
                token => Command.Capture(_folder.StartAndroidCli("emulator", "stop", Name), token),
                cancellationToken
            );

        await Poll.Until(
            StopTimeout,
            TimeSpan.FromMilliseconds(500),
            _ => Task.FromResult(!IsRunning()),
            cancellationToken
        );
    }

    private async Task<string?> FindSerial(CancellationToken cancellationToken)
    {
        var devices = await Adb.OnlineDevices(_folder, cancellationToken);
        foreach (var serial in devices.Where(serial => serial.StartsWith("emulator-", StringComparison.Ordinal)))
        {
            var name = await new Adb(_folder, serial).Run(["emu", "avd", "name"], cancellationToken);
            if (name.Split('\n')[0].Trim() == Name)
                return serial;
        }

        return null;
    }
}
