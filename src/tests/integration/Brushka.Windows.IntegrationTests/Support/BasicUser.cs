using System.Diagnostics;
using System.Text;

namespace Brushka.Windows.IntegrationTests.Support;

// Runs programs without administrator rights. The caller has to be elevated for that to make a difference.
internal static class BasicUser
{
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(20);

    // runas starts the process and returns at once, so the test waits for what the process leaves behind.
    public static async Task Start(string command, Func<bool> isDone, CancellationToken cancellationToken)
    {
        using var process = Process.Start(
            new ProcessStartInfo("runas.exe", $"/trustlevel:0x20000 \"{command.Replace("\"", "\\\"")}\"")
            {
                CreateNoWindow = true,
                UseShellExecute = false,
            }
        )!;
        var deadline = DateTime.UtcNow + _timeout;
        while (!isDone() && DateTime.UtcNow < deadline)
            await Task.Delay(100, cancellationToken);

        isDone().ShouldBeTrue("The process of the basic user did not finish.");
    }

    // Returns "ok" or the type name of the exception that the script throws.
    public static async Task<string> RunPowerShell(string script, CancellationToken cancellationToken)
    {
        using var folder = new TempFolder();
        var result = folder.Combine("result.txt");
        var reporting = $$"""
            $result = 'ok'
            try { {{script}} } catch { $result = $_.Exception.GetBaseException().GetType().Name }
            Set-Content -LiteralPath '{{result}}.part' -Value $result
            Move-Item -LiteralPath '{{result}}.part' -Destination '{{result}}'
            """;
        var encoded = Convert.ToBase64String(Encoding.Unicode.GetBytes(reporting));
        var command = $"powershell.exe -NoProfile -EncodedCommand {encoded}";
        await Start(command, () => File.Exists(result), cancellationToken);
        var text = await File.ReadAllTextAsync(result, cancellationToken);
        return text.Trim();
    }
}
