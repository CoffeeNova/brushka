using Microsoft.Playwright;

namespace Brushka.E2ETests.Support.Stack;

internal static class Chromium
{
    public static void Install()
    {
        var exitCode = Program.Main(["install", "chromium"]);
        if (exitCode != 0)
            throw new InvalidOperationException($"Playwright Chromium installation failed with exit code {exitCode}.");
    }
}
