using AngleSharp.Dom;
using Brushka.Shared.Contracts.Policies;
using Brushka.Web.Panel.Features.Rules;
using Bunit;

namespace Brushka.Web.Panel.UnitTests.Features.Rules;

public abstract class LimitFormTest : RulesTest
{
    private protected const string BackCall = "history.back";
    private protected const string SaveLabel = "Save";
    private protected const string NoLimit = "No limit";

    private protected IRenderedComponent<App> OpenForm(string day) => Open(FormAddress(Den, day));

    // As after a press on a day of the limits page.
    private protected IRenderedComponent<App> OpenFormFromLimits(string day)
    {
        var app = Open(LimitsAddress(Den));
        Navigate(app, FormAddress(Den, day), LimitFormEntry.OpenedFromLimits);
        return app;
    }

    private protected static void Submit(IRenderedComponent<App> app) => app.Find("main form").Submit();

    private protected static IElement Field(IRenderedComponent<App> app, string label)
    {
        var id = app.FindAll("main label").Single(item => item.TextContent.Trim() == label).GetAttribute("for");
        return app.Find($"#{id}");
    }

    private protected static void TypeTime(IRenderedComponent<App> app, string hours, string minutes)
    {
        Field(app, "Hours").Input(hours);
        Field(app, "Minutes").Input(minutes);
    }

    private protected static void AssertTime(IRenderedComponent<App> app, string hours, string minutes)
    {
        Field(app, "Hours").GetAttribute("value").ShouldBe(hours);
        Field(app, "Minutes").GetAttribute("value").ShouldBe(minutes);
    }

    private protected static void ToggleDay(IRenderedComponent<App> app, string day)
    {
        var box = DayBox(app, day);
        box.Change(!box.HasAttribute("checked"));
    }

    private protected static string[] ChosenDays(IRenderedComponent<App> app) =>
        [
            .. app.FindAll("main input[type=checkbox][aria-label]")
                .Where(box => box.HasAttribute("checked"))
                .Select(box => box.GetAttribute("aria-label")!),
        ];

    private protected static string AlertText(IRenderedComponent<App> app) =>
        app.Find("main [role=alert]").TextContent.Trim();

    private protected List<(ChildPolicyRequest Policy, string Tag)> SentPolicies() =>
        [
            .. Context
                .RulesClient.ReceivedCalls()
                .Where(call => call.GetMethodInfo().Name == nameof(IRulesClient.SavePolicy))
                .Select(call => call.GetArguments())
                .Select(arguments => ((ChildPolicyRequest)arguments[1]!, (string)arguments[2]!)),
        ];

    private static IElement DayBox(IRenderedComponent<App> app, string day) =>
        app.Find($"main input[type=checkbox][aria-label={day}]");
}
