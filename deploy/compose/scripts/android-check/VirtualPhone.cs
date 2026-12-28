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
}
