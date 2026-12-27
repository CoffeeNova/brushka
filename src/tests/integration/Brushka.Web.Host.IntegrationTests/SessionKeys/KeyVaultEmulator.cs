using System.Net;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Azure.Core;
using Azure.Core.Pipeline;
using Azure.Security.KeyVault.Secrets;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;

namespace Brushka.Web.Host.IntegrationTests.SessionKeys;

internal sealed class KeyVaultEmulator : IAsyncDisposable
{
    private const string Image =
        "jamesgoulddev/azure-keyvault-emulator@sha256:0c4edcd9fa9bc183da2ff5aec63c472527395a1cc9611a6446d72a0ad0da970b";
    private const string CertificatePath = "/certs/emulator.pfx";
    private const string CertificatePassword = "emulator";
    private const string TokenPath = "/token";
    private const ushort Port = 4997;

    private readonly IContainer _container;
    private readonly HttpClient _http;

    private KeyVaultEmulator(IContainer container, HttpClient http, SecretClient client)
    {
        _container = container;
        _http = http;
        Client = client;
    }

    public SecretClient Client { get; }

    public static async Task<KeyVaultEmulator> Start()
    {
        using var certificate = CreateCertificate();
        var thumbprint = certificate.GetCertHashString(HashAlgorithmName.SHA256);
        var container = CreateContainer(certificate.Export(X509ContentType.Pfx, CertificatePassword), thumbprint);
        await container.StartAsync();

        var http = new HttpClient(TrustOnly(thumbprint))
        {
            BaseAddress = new Uri($"https://127.0.0.1:{container.GetMappedPublicPort(Port)}"),
        };
        var token = await http.GetStringAsync(new Uri(TokenPath, UriKind.Relative));
        return new KeyVaultEmulator(container, http, CreateClient(http, token.Trim('"')));
    }

    public async ValueTask DisposeAsync()
    {
        _http.Dispose();
        await _container.DisposeAsync();
    }

    private static IContainer CreateContainer(byte[] certificate, string thumbprint) =>
        new ContainerBuilder(Image)
            .WithPortBinding(Port, assignRandomHostPort: true)
            .WithResourceMapping(certificate, FilePath.Of(CertificatePath))
            .WithWaitStrategy(
                Wait.ForUnixContainer()
                    .UntilHttpRequestIsSucceeded(request =>
                        request
                            .UsingTls()
                            .ForPort(Port)
                            .ForPath(TokenPath)
                            .UsingHttpMessageHandler(TrustOnly(thumbprint))
                    )
            )
            .Build();

    private static SecretClient CreateClient(HttpClient http, string token) =>
        new(
            http.BaseAddress,
            new FixedCredential(token),
            // The emulator names a resource in its challenge that is not its own address.
            new SecretClientOptions
            {
                Transport = new HttpClientTransport(http),
                DisableChallengeResourceVerification = true,
            }
        );

    private static HttpClientHandler TrustOnly(string thumbprint) =>
        new()
        {
            ServerCertificateCustomValidationCallback = (_, certificate, _, _) =>
                certificate?.GetCertHashString(HashAlgorithmName.SHA256) == thumbprint,
        };

    private static X509Certificate2 CreateCertificate()
    {
        using var key = RSA.Create(2048);
        var request = new CertificateRequest("CN=localhost", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        var names = new SubjectAlternativeNameBuilder();
        names.AddDnsName("localhost");
        names.AddIpAddress(IPAddress.Loopback);
        request.CertificateExtensions.Add(names.Build());
        return request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1));
    }

    private sealed class FixedCredential : TokenCredential
    {
        private readonly AccessToken _token;

        public FixedCredential(string token)
        {
            _token = new AccessToken(token, DateTimeOffset.UtcNow.AddHours(1));
        }

        public override AccessToken GetToken(TokenRequestContext requestContext, CancellationToken cancellationToken) =>
            _token;

        public override ValueTask<AccessToken> GetTokenAsync(
            TokenRequestContext requestContext,
            CancellationToken cancellationToken
        ) => ValueTask.FromResult(_token);
    }
}
