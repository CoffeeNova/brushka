using System.Xml.Linq;
using Azure;
using Azure.Security.KeyVault.Secrets;
using Brushka.Web.Host.SessionKeys;

namespace Brushka.Web.Host.UnitTests.SessionKeys;

public sealed class KeyVaultKeyRepositoryTests
{
    private const string SecretName = "panel-session-keys";

    private SecretClient _vault;
    private KeyVaultKeyRepository _repository;

    [SetUp]
    public void CreateRepository()
    {
        _vault = Substitute.For<SecretClient>();
        _repository = new KeyVaultKeyRepository(_vault);
    }

    [Test]
    public void GetAllElements_ReturnsEveryKey_WhenVersionsAreEnabled()
    {
        // Arrange
        StoreVersions(Version("v1"), Version("v2"));

        // Act
        var elements = _repository.GetAllElements();

        // Assert
        elements.Select(element => element.Attribute("id")?.Value).ShouldBe(["v1", "v2"], ignoreOrder: true);
    }

    [Test]
    public void GetAllElements_SkipsVersion_WhenItIsDisabled()
    {
        // Arrange
        StoreVersions(Version("v1"), Version("v2", enabled: false));

        // Act
        var elements = _repository.GetAllElements();

        // Assert
        elements.ShouldHaveSingleItem().Attribute("id")?.Value.ShouldBe("v1");
        _vault.DidNotReceive().GetSecret(SecretName, "v2", Arg.Any<CancellationToken>());
    }

    [Test]
    public void GetAllElements_ReturnsNothing_WhenSecretDoesNotExist()
    {
        // Arrange
        FailListing(404);

        // Act
        var elements = _repository.GetAllElements();

        // Assert
        elements.ShouldBeEmpty();
    }

    [TestCase(403)]
    [TestCase(500)]
    public void GetAllElements_Throws_WhenVaultFails(int status)
    {
        // Arrange
        var failure = FailListing(status);

        // Act and Assert
        Should.Throw<RequestFailedException>(() => _repository.GetAllElements()).ShouldBeSameAs(failure);
    }

    [Test]
    public void GetAllElements_Throws_WhenListedVersionCannotBeRead()
    {
        // Arrange
        StoreVersions(Version("v1"));
        var failure = new RequestFailedException(404, "refused");
        _vault.GetSecret(SecretName, "v1", Arg.Any<CancellationToken>()).Returns(_ => throw failure);

        // Act and Assert
        Should.Throw<RequestFailedException>(() => _repository.GetAllElements()).ShouldBeSameAs(failure);
    }

    [Test]
    public void StoreElement_AddsVersion_WhenKeyIsNew()
    {
        // Arrange
        KeyVaultSecret? stored = null;
        _vault.SetSecret(Arg.Do<KeyVaultSecret>(secret => stored = secret), Arg.Any<CancellationToken>());
        var key = Key("new");

        // Act
        _repository.StoreElement(key, "key-new");

        // Assert
        var secret = stored.ShouldNotBeNull();
        secret.Name.ShouldBe(SecretName);
        secret.Properties.ContentType.ShouldBe("application/xml");
        XNode.DeepEquals(XElement.Parse(secret.Value), key).ShouldBeTrue();
    }

    [Test]
    public void StoreElement_Throws_WhenVaultFails()
    {
        // Arrange
        var failure = new RequestFailedException(403, "refused");
        _vault.SetSecret(Arg.Any<KeyVaultSecret>(), Arg.Any<CancellationToken>()).Returns(_ => throw failure);

        // Act and Assert
        Should
            .Throw<RequestFailedException>(() => _repository.StoreElement(Key("new"), "key-new"))
            .ShouldBeSameAs(failure);
    }

    private static XElement Key(string id) => new("key", new XAttribute("id", id), new XElement("value", "c2VjcmV0"));

    private static SecretProperties Version(string version, bool enabled = true)
    {
        var properties = SecretModelFactory.SecretProperties(name: SecretName, version: version);
        properties.Enabled = enabled;
        return properties;
    }

    private void StoreVersions(params SecretProperties[] versions)
    {
        var page = Page<SecretProperties>.FromValues(versions, null, Substitute.For<Response>());
        SetPages([page]);
        foreach (var version in versions)
        {
            var secret = SecretModelFactory.KeyVaultSecret(version, Key(version.Version).ToString());
            _vault
                .GetSecret(SecretName, version.Version, Arg.Any<CancellationToken>())
                .Returns(Response.FromValue(secret, Substitute.For<Response>()));
        }
    }

    // The SDK sends the request when the pages are read, not when the method is called.
    private RequestFailedException FailListing(int status)
    {
        var failure = new RequestFailedException(status, "refused");
        SetPages(Enumerable.Range(0, 1).Select<int, Page<SecretProperties>>(_ => throw failure));
        return failure;
    }

    private void SetPages(IEnumerable<Page<SecretProperties>> pages) =>
        _vault
            .GetPropertiesOfSecretVersions(SecretName, Arg.Any<CancellationToken>())
            .Returns(Pageable<SecretProperties>.FromPages(pages));
}
