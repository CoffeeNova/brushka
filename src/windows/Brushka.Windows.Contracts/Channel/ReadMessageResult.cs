namespace Brushka.Windows.Contracts.Channel;

public sealed record MessageReceived<T>(T Message);

public enum MessageProblem
{
    TooLong,
    Malformed,
}

public sealed record InvalidMessageError(MessageProblem Problem);

public union ReadMessageResult<T>(MessageReceived<T>, InvalidMessageError);
