using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;

internal sealed class VirtualPhone
{
    public const string Name = "brushka";

    // The panel needs WebAssembly exception handling, which Chrome 133 of the Android 16 image does not have.
    public const string Image = "system-images/android-37.2/google_apis_playstore/x86_64";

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
        tag.id=google_apis_playstore
        target=android-37.2
        vm.heapSize=228
        """;

    private const double SettledLoad = 3;
    private static readonly TimeSpan StartTimeout = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan SettleTimeout = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan StopTimeout = TimeSpan.FromMinutes(1);
    private readonly CheckFolder _folder;

    public VirtualPhone(CheckFolder folder) => _folder = folder;

    private string DataFolder => Path.Combine(_folder.AvdHome, $"{Name}.avd");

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
            target=android-37.2
            """;
        await File.WriteAllTextAsync(PointerFile(_folder), pointer, cancellationToken);
    }

    public bool IsRunning()
    {
        var processes = Processes();
        processes.ForEach(process => process.Dispose());
        return processes.Count > 0;
    }

    public async Task<string> Start(CancellationToken cancellationToken)
    {
        var startInfo = _folder.StartAndroidCli("emulator", "start", "--headless", Name);
        var log = Path.Combine(_folder.Root, "emulator-start.log");
        using var process = DetachedProcess.Start(startInfo, log);
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limit.CancelAfter(StartTimeout);
        try
        {
            await process.WaitForExitAsync(limit.Token);
        }
        finally
        {
            // After a timeout or Ctrl+C the tool would go on waiting for the emulator.
            if (!process.HasExited)
                process.Kill();
        }

        return await FindSerial(cancellationToken)
            ?? throw new ScriptFailure($"The emulator did not start. See {log}.");
    }

    // Right after a cold start Android is busy for minutes, and Chrome does not answer in time.
    public static async Task WaitUntilSettled(Adb adb, CancellationToken cancellationToken)
    {
        var deadline = DateTimeOffset.UtcNow + SettleTimeout;
        while (DateTimeOffset.UtcNow < deadline)
        {
            var load = await adb.Shell("cat /proc/loadavg", cancellationToken);
            if (double.Parse(load.Split(' ')[0], CultureInfo.InvariantCulture) < SettledLoad)
                return;

            await Task.Delay(TimeSpan.FromSeconds(3), cancellationToken);
        }

        Console.WriteLine("The emulator is still busy. The check can be slow.");
    }

    // The stop saves the state of the emulator, which makes the next start fast.
    public async Task Stop(CancellationToken cancellationToken)
    {
        if (await FindSerial(cancellationToken) is not null)
            await Command.Capture(_folder.StartAndroidCli("emulator", "stop", Name), cancellationToken);

        var deadline = DateTimeOffset.UtcNow + StopTimeout;
        while (IsRunning() && DateTimeOffset.UtcNow < deadline)
            await Task.Delay(TimeSpan.FromMilliseconds(500), cancellationToken);

        foreach (var process in Processes())
        {
            using (process)
            {
                process.Kill();
                await process.WaitForExitAsync(cancellationToken);
            }
        }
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

    // Only processes of this installation: the developer can run another emulator.
    private List<Process> Processes()
    {
        var folder = Path.GetDirectoryName(_folder.Emulator)! + Path.DirectorySeparatorChar;
        var (own, others) = Process
            .GetProcesses()
            .Aggregate((Own: new List<Process>(), Others: new List<Process>()), (lists, process) =>
            {
                (IsIn(folder, process) ? lists.Own : lists.Others).Add(process);
                return lists;
            });
        others.ForEach(process => process.Dispose());
        return own;
    }

    private static bool IsIn(string folder, Process process)
    {
        try
        {
            return process.MainModule?.FileName.StartsWith(folder, StringComparison.OrdinalIgnoreCase) == true;
        }
        // Belongs to the system or has just exited: not an emulator of this user.
        catch (Exception exception) when (exception is Win32Exception or InvalidOperationException)
        {
            return false;
        }
    }
}
