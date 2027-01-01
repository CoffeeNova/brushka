using System.Text.Json;
using System.Text.Json.Serialization;
using Brushka.Shared.Contracts.Devices;
using Brushka.Shared.Contracts.Families;
using Brushka.Shared.Contracts.Identity.Parents;
using Brushka.Shared.Contracts.Panel;
using Brushka.Shared.Contracts.Policies;
using Brushka.Shared.Contracts.Usage;

namespace Brushka.Web.Panel.Api;

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(SignedInParentResponse))]
[JsonSerializable(typeof(ParentResponse))]
[JsonSerializable(typeof(IReadOnlyList<FamilySummaryResponse>))]
[JsonSerializable(typeof(FamilyResponse))]
[JsonSerializable(typeof(CreateFamilyRequest))]
[JsonSerializable(typeof(ChildProfileRequest))]
[JsonSerializable(typeof(ChildProfileResponse))]
[JsonSerializable(typeof(IReadOnlyList<DeviceResponse>))]
[JsonSerializable(typeof(PairingPreviewRequest))]
[JsonSerializable(typeof(PairingPreviewResponse))]
[JsonSerializable(typeof(ConfirmPairingRequest))]
[JsonSerializable(typeof(DeviceResponse))]
[JsonSerializable(typeof(IReadOnlyList<DeviceAccountResponse>))]
[JsonSerializable(typeof(MapAccountRequest))]
[JsonSerializable(typeof(ChildPolicyResponse))]
[JsonSerializable(typeof(ChildPolicyRequest))]
[JsonSerializable(typeof(ChildStatusResponse))]
[JsonSerializable(typeof(JsonElement))]
internal sealed partial class PanelJsonContext : JsonSerializerContext;
