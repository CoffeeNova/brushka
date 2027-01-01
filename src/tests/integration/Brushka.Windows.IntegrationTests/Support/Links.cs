using System.Diagnostics;

namespace Brushka.Windows.IntegrationTests.Support;

internal static class Links
{
    public static async Task CreateAsAdministrator(string link, string target, CancellationToken cancellationToken)
    {
        await Mklink($"/J \"{link}\" \"{target}\"", cancellationToken);
        File.GetAttributes(link).HasFlag(FileAttributes.ReparsePoint).ShouldBeTrue();
    }

    public static Task CreateAsBasicUser(string link, string target, CancellationToken cancellationToken) =>
        BasicUser.Start($"cmd /c mklink /J \"{link}\" \"{target}\"", () => Directory.Exists(link), cancellationToken);

    private static async Task Mklink(string arguments, CancellationToken cancellationToken)
    {
        using var process = Process.Start(
            new ProcessStartInfo("cmd.exe", $"/c mklink {arguments}")
            {
                CreateNoWindow = true,
                UseShellExecute = false,
                RedirectStandardOutput = true,
            }
        )!;
        await process.WaitForExitAsync(cancellationToken);
    }
}
