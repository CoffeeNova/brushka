using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json.Nodes;

internal sealed class InstallCommand
{
    private const string LicenseUrl = "https://developer.android.com/studio/terms";
    private const string AndroidCliUrl = "https://dl.google.com/android/cli/1.1.17205650/windows_x86_64/android.exe";
    private const string AndroidCliSha256 = "e269c90f03f14750050ee2d9f9d84e7caf1b3f86aea1b9f009c8099ea73d5d17";

    // A newer version can change what the script reads from adb and the emulator.
    private const string PlatformToolsVersion = "37.0.3";
    private const string EmulatorVersion = "37.3.10";
    private const string PackageName = "chrome-devtools-mcp";
    private const string PackageVersion = "1.17.0";

    private readonly CheckFolder _folder;
    private readonly CheckStore _store;

    public InstallCommand(CheckFolder folder, CheckStore store)
    {
        _folder = folder;
        _store = store;
    }

    public async Task<int> Run(InstallInvocation invocation, CancellationToken cancellationToken)
    {
        if (!invocation.LicenseAccepted)
            throw new ScriptFailure(
                $"Read the terms of the Android SDK at {LicenseUrl}. If you accept them, add {CommandLine.AcceptLicense}."
            );

        using var locked = await _store.Lock(cancellationToken);
        await RequireNoCheck(cancellationToken);
        await Step("Android CLI", HasAndroidCli(), () => DownloadAndroidCli(cancellationToken));
        await InstallPinned("platform tools", "platform-tools", PlatformToolsVersion, cancellationToken);
        await InstallPinned("emulator", "emulator", EmulatorVersion, cancellationToken);
        await InstallVirtualPhone(cancellationToken);
        await Step("page tool", await HasPackage(cancellationToken), () => InstallPackage(cancellationToken));
        return 0;
    }

    // A running check uses the tools that would be replaced.
    private async Task RequireNoCheck(CancellationToken cancellationToken)
    {
        if (await _store.Read(cancellationToken) is not null || new VirtualPhone(_folder).IsRunning())
            throw new ScriptFailure("A check or its emulator still runs. Run the down command first.");
    }

    private async Task InstallPinned(string item, string package, string version, CancellationToken cancellationToken)
    {
        var exists = await HasRevision(package, version, cancellationToken);
        // A running program, such as the adb server, keeps its file in use.
        if (!exists)
            await OwnProcesses.Kill(Path.Combine(_folder.Sdk, package), cancellationToken);
        await Step(item, exists, () => InstallSdk($"{package}@{version}", cancellationToken));
    }

    private async Task InstallVirtualPhone(CancellationToken cancellationToken)
    {
        var image = VirtualPhone.ImageFile(_folder);
        await Step("system image", File.Exists(image), () => InstallSdk(VirtualPhone.Image, cancellationToken));
        var phone = new VirtualPhone(_folder);
        await Step("virtual phone", File.Exists(VirtualPhone.PointerFile(_folder)), () =>
            phone.Create(cancellationToken)
        );
    }

    private static async Task Step(string item, bool exists, Func<Task> install)
    {
        if (!exists)
            await install();
        Report.Line(item, exists ? "exists" : "installed");
    }

    private bool HasAndroidCli() => File.Exists(_folder.AndroidCli);

    // The file gets its final name only after the check, so an interrupted download never runs.
    private async Task DownloadAndroidCli(CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_folder.AndroidCli)!);
        var temporary = $"{_folder.AndroidCli}.tmp";
        using var http = new HttpClient();
        var content = await http.GetByteArrayAsync(new Uri(AndroidCliUrl), cancellationToken);
        if (Convert.ToHexStringLower(SHA256.HashData(content)) != AndroidCliSha256)
            throw new ScriptFailure($"{AndroidCliUrl} has another checksum than expected. Nothing was installed.");

        await File.WriteAllBytesAsync(temporary, content, cancellationToken);
        File.Move(temporary, _folder.AndroidCli, overwrite: true);
    }

    private async Task<bool> HasRevision(string package, string revision, CancellationToken cancellationToken)
    {
        var path = Path.Combine(_folder.Sdk, package, "source.properties");
        if (!File.Exists(path))
            return false;

        var lines = await File.ReadAllLinesAsync(path, cancellationToken);
        return lines.Contains($"Pkg.Revision={revision}");
    }

    // Several gigabytes, so the progress of the tool goes to the console.
    private async Task InstallSdk(string package, CancellationToken cancellationToken)
    {
        var exitCode = await Command.Attach(
            _folder.StartAndroidCli("sdk", "install", "--force", package),
            cancellationToken
        );
        if (exitCode != 0)
            throw new ScriptFailure($"Installing {package} failed with {exitCode}.");
    }

    private async Task<bool> HasPackage(CancellationToken cancellationToken)
    {
        var path = Path.Combine(_folder.Package, "package.json");
        if (!File.Exists(path))
            return false;

        var manifest = JsonNode.Parse(await File.ReadAllTextAsync(path, cancellationToken));
        return manifest?["version"]?.GetValue<string>() == PackageVersion;
    }

    private async Task InstallPackage(CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(_folder.PackageFolder);
        string[] arguments = ["install", "--prefix", _folder.PackageFolder, $"{PackageName}@{PackageVersion}"];
        string[] options = ["--ignore-scripts", "--no-audit", "--no-fund"];
        var startInfo = new ProcessStartInfo(NodeTools.Find(NodeTools.Npm), [.. arguments, .. options]);
        var result = await Command.Capture(startInfo, cancellationToken);
        if (result.ExitCode != 0)
            throw new ScriptFailure($"Installing {PackageName} failed: {result.Error.Trim()}");
    }
}
