using System.Text.Json.Serialization;

namespace Brushka.Windows.Contracts.Pairing;

[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(ResetPairing), "resetPairing")]
public closed record ResetRequest;

public sealed record ResetPairing : ResetRequest;

[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(ResetDone), "resetDone")]
[JsonDerivedType(typeof(ResetFailed), "resetFailed")]
public closed record ResetReply;

public sealed record ResetDone : ResetReply;

public sealed record ResetFailed : ResetReply;
