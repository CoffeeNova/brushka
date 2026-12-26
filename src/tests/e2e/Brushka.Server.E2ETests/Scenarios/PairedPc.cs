using Brushka.Server.E2ETests.Api.Models;
using Brushka.Server.E2ETests.Devices;

namespace Brushka.Server.E2ETests.Scenarios;

internal sealed record PairedPc(Guid DeviceId, PairingIdentityResponse Identity, SimulatedPc Pc);
