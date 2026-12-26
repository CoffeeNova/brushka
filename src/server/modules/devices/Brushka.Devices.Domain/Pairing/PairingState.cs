namespace Brushka.Devices.Domain.Pairing;

public enum PairingState
{
    Pending,
    Expired,
    Claimed,
    ClaimLapsed,
    Completed,
    Abandoned,
}
