using Brushka.Web.Panel.Session;

namespace Brushka.Web.Panel.UnitTests.Session;

public sealed class ReturnAddressTests
{
    [TestCase("/", "/")]
    [TestCase("/devices?code=AB%26CD&name=%D0%90%D0%BD%D1%8F", "/devices?code=AB%26CD&name=%D0%90%D0%BD%D1%8F")]
    [TestCase("/devices/add?code=BCDF-GHJK", "/devices/add?code=BCDF-GHJK")]
    [TestCase("/?signIn=failed", "/")]
    [TestCase("/family?signOut=incomplete&x=1", "/family?x=1")]
    [TestCase("/family?signInX=1", "/family?signInX=1")]
    [TestCase("/family?x=1#top", "/family?x=1")]
    public void From_ReturnsPathAndQuery_WhenAddressIsOfThePanel(string address, string expected)
    {
        // Act
        var returnAddress = ReturnAddress.From($"https://panel.test{address}");

        // Assert
        returnAddress.ShouldBe(expected);
    }
}
