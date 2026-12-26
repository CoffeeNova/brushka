namespace Brushka.Windows.Contracts.Channel;

public static class ChannelProtocol
{
    public const int Version = 1;

    /// <summary>The longest line in bytes, without the line end.</summary>
    public const int MaxLineBytes = 16 * 1024;

    public const string PipeArgument = "--pipe";

    public const string DevelopmentPipeName = "brushka-dev";
}
