using Brushka.Shared.Theming.Cli;

namespace Brushka.Shared.Theming;

internal static class Program
{
    public static int Main(string[] args) => new GeneratorCommand(new ThemeFiles(), Console.Error).Run(args);
}
