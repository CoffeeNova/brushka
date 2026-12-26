using System.ComponentModel.DataAnnotations;

namespace Brushka.Shared.Contracts.Devices;

public sealed record PairingPreviewRequest(
    [property: Required] Guid FamilyId,
    [property: Required, StringLength(PairingFields.UserCodeMaxLength)] string UserCode
)
{
    public override string ToString() => $"{nameof(PairingPreviewRequest)} {FamilyId}";
}
