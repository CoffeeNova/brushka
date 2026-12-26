using Brushka.Shared.Policy.Days;

namespace Brushka.Shared.Policy.Limits;

public union DailyLimitResult(DailyLimitEvaluation, UnknownTimeZoneError);
