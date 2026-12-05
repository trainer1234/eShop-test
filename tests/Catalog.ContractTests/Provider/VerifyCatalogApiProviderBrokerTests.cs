using PactNet;
using PactNet.Infrastructure.Outputters;
using PactNet.Verifier;

namespace eShop.Catalog.ContractTests.Provider;

/// <summary>
/// OSS Pact Broker provider demo: verify Catalog.API against pacts fetched from the broker
/// (not the repo-local <c>pacts/</c> folder). Class name is prefixed with Verify so it sorts
/// after consumer publish tests when the assembly is single-threaded.
/// </summary>
public sealed class VerifyCatalogApiProviderBrokerTests : IAsyncLifetime
{
    private readonly CatalogProviderHost _host = new();

    public async ValueTask InitializeAsync()
    {
        await _host.StartAsync();
    }

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    [Fact]
    public async Task CatalogApi_Honours_Http_Pact_From_OssBroker()
    {
        if (!await PactBrokerSettings.IsBrokerAvailableAsync(cancellationToken: Xunit.TestContext.Current.CancellationToken))
        {
            Assert.Skip(
                $"OSS Pact Broker is not reachable at '{PactBrokerSettings.EffectiveBaseUri}'. " +
                "Start it with: docker compose -f tests/Catalog.ContractTests/broker/docker-compose.yml up -d " +
                "and run CatalogServiceConsumerBrokerTests first to publish a pact.");
        }

        var config = new PactVerifierConfig
        {
            Outputters = new List<IOutput>
            {
                new ConsolePactOutput()
            },
            LogLevel = PactLogLevel.Information
        };

        using var verifier = new PactVerifier(PactPaths.HttpProviderName, config);

        PactBrokerSettings
            .ConfigureBrokerSource(verifier.WithHttpEndpoint(_host.ServerUri))
            .WithProviderStateUrl(new Uri(_host.ServerUri, "/provider-states"))
            .Verify();
    }
}
