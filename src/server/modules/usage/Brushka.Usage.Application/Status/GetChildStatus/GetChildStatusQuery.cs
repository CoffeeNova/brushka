using Brushka.BuildingBlocks.Contracts.Errors;
using Brushka.Usage.Application.Status.Models;
using Mediator;

namespace Brushka.Usage.Application.Status.GetChildStatus;

public sealed record GetChildStatusQuery(Guid ChildId) : IQuery<GetChildStatusResult>;

public sealed record UnknownFamilyTimeZoneError : IError;

public union GetChildStatusResult(ChildStatusModel, NotFoundError, UnknownFamilyTimeZoneError);
