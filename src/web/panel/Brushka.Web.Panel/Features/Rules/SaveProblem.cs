namespace Brushka.Web.Panel.Features.Rules;

internal enum SaveProblem
{
    None,
    Unavailable,
    Changed,

    // The policy changed, and reading it again failed.
    ChangedAndUnread,
}
