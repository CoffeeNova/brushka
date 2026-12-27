using System.IO.Pipes;

namespace Brushka.Windows.Contracts.Channel;

public static class ChannelProtocol
{
    public const int Version = 1;

    /// <summary>The longest line in bytes, without the line end.</summary>
    public const int MaxLineBytes = 16 * 1024;

    public const string PipeArgument = "--pipe";

    public const string DevelopmentPipeName = "brushka-dev";

    // The service grants exactly these and an agent asks for them: one that asks for more, as PipeDirection.InOut
    // does, is refused. They leave out creating further instances of the pipe.
    public const PipeAccessRights ClientRights =
        PipeAccessRights.ReadData
        | PipeAccessRights.WriteData
        | PipeAccessRights.ReadAttributes
        | PipeAccessRights.WriteAttributes
        | PipeAccessRights.ReadPermissions
        | PipeAccessRights.Synchronize;
}
