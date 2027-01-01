using AngleSharp.Dom;
using Bunit;

namespace Brushka.Web.Panel.UnitTests;

internal static class RenderedPage
{
    public static void Press(IRenderedComponent<App> app, string label) => Button(app, label).Click();

    public static IElement Button(IRenderedComponent<App> app, string label) =>
        app.FindAll("main button").Single(button => button.TextContent.Trim() == label);

    public static string MainText(IRenderedComponent<App> app) => app.Find("main").TextContent;
}
