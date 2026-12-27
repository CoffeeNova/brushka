namespace Brushka.Usage.Domain.Intervals;

public enum RejectionReason
{
    Invalid,
    NotMapped,
    BeforeMapping,
    InFuture,
    TooOld,
}
