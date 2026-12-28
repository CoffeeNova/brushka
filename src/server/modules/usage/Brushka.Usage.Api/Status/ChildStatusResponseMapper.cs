using Brushka.Shared.Contracts.Usage;
using Brushka.Usage.Application.Status.Models;
using Riok.Mapperly.Abstractions;

namespace Brushka.Usage.Api.Status;

[Mapper]
internal static partial class ChildStatusResponseMapper
{
    public static partial ChildStatusResponse ToResponse(ChildStatusModel model);
}
