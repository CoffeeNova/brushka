using System.Diagnostics;

// One folder for all checkouts, because the tools are large and only one check runs at a time.
internal sealed record CheckFolder(string Root)
{
    public string AndroidCli => Path.Combine(Root, "cli", "android.exe");

    public string Sdk => Path.Combine(Root, "sdk");

    public string AvdHome => Path.Combine(UserHome, "avd");

    public string Adb => Path.Combine(Sdk, "platform-tools", "adb.exe");

    public string Emulator => Path.Combine(Sdk, "emulator", "emulator.exe");

    public string PackageFolder => Path.Combine(Root, "node");

    public string Package => Path.Combine(PackageFolder, "node_modules", "chrome-devtools-mcp");

    public string Screenshots => Path.Combine(Root, "screenshots");

    public string StatePath => Path.Combine(Root, "state.json");

    // Outside the folder, so that remove can delete the folder while it holds the lock.
    public string LockPath => $"{Root}.lock";

    public bool IsInstalled =>
        File.Exists(AndroidCli)
        && File.Exists(Adb)
        && File.Exists(Emulator)
        && File.Exists(VirtualPhone.ImageFile(this))
        && File.Exists(VirtualPhone.PointerFile(this))
        && Directory.Exists(Package);

    private string UserHome => Path.Combine(Root, "home");

    public static async Task<CheckFolder> Find(CancellationToken cancellationToken)
    {
        var mainRoot = await Repository.FindMainRoot(cancellationToken);
        return new CheckFolder(Path.Combine(mainRoot, ".scratch", "android-check"));
    }

    public void RequireInstalled()
    {
        if (!IsInstalled)
            throw new ScriptFailure("The tools are not installed. Run the install command first.");
    }

    // The emulator looks for the virtual phone in the third folder only when it is named.
    public ProcessStartInfo Start(string fileName, IEnumerable<string> arguments)
    {
        var startInfo = new ProcessStartInfo(fileName, arguments);
        startInfo.Environment["ANDROID_HOME"] = Sdk;
        startInfo.Environment["ANDROID_USER_HOME"] = UserHome;
        startInfo.Environment["ANDROID_AVD_HOME"] = AvdHome;
        return startInfo;
    }

    public ProcessStartInfo StartAndroidCli(params IEnumerable<string> arguments) =>
        Start(AndroidCli, ["--no-metrics", .. arguments]);
}
