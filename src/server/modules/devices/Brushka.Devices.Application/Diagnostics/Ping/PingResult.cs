using Brushka.BuildingBlocks.Contracts.Errors;

namespace Brushka.Devices.Application.Diagnostics.Ping;

public union PingResult(Pong, PingRejectedError);

public sealed record Pong;

public sealed record PingRejectedError : IError;
