namespace Brushka.Windows.Contracts.Channel;

public static class ChannelProtocol
{
    // Service and agent are installed together, so there is no compatibility between versions.
    public const int Version = 1;

    /// <summary>The longest line in bytes, without the line end.</summary>
    public const int MaxLineBytes = 16 * 1024;

    public const string PipeArgument = "--pipe";

    public const string DevelopmentPipeName = "brushka-dev";
}
