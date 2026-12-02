using PactNet;
using PactNet.Infrastructure.Outputters;
using PactNet.Verifier;

namespace eShop.Catalog.ContractTests.Provider;

/// <summary>
/// Replays the WebApp→Catalog.API pact against a live Catalog provider host.
/// Run consumer tests first (or keep the committed pact under ./pacts).
/// </summary>
public sealed class CatalogApiProviderTests : IAsyncLifetime
{
    private readonly CatalogProviderHost _host = new();

    public async ValueTask InitializeAsync()
    {
        await _host.StartAsync();
    }

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    [Fact]
    public void CatalogApi_Honours_Pact_With_WebApp()
    {
        Assert.True(
            File.Exists(PactPaths.PactFilePath),
            $"Missing pact file at '{PactPaths.PactFilePath}'. Run {nameof(Consumer.CatalogServiceConsumerTests)} first.");

        var config = new PactVerifierConfig
        {
            Outputters = new List<IOutput>
            {
                new ConsolePactOutput()
            },
            LogLevel = PactLogLevel.Information
        };

        using var verifier = new PactVerifier(PactPaths.ProviderName, config);

        verifier
            .WithHttpEndpoint(_host.ServerUri)
            .WithFileSource(new FileInfo(PactPaths.PactFilePath))
            .WithProviderStateUrl(new Uri(_host.ServerUri, "/provider-states"))
            .Verify();
    }
}
