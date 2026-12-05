using System.Net.Http.Headers;
using Asp.Versioning;
using Asp.Versioning.Http;
using eShop.Catalog.ContractTests.Consumer;
using eShop.Catalog.ContractTests.Provider;
using eShop.WebAppComponents.Catalog;
using eShop.WebAppComponents.Services;
using PactNet;
using PactNet.Infrastructure.Outputters;
using PactNet.Verifier;

namespace eShop.Catalog.ContractTests.Broker;

/// <summary>
/// Single sequential OSS broker demo: publish then verify in one test so CI cannot
/// race the two halves (Microsoft.Testing.Platform may not honour class-name order).
/// </summary>
public sealed class CatalogOssBrokerEndToEndTests : IAsyncLifetime
{
    private readonly CatalogProviderHost _host = new();
    private readonly IPactBuilderV4 _pact;

    public CatalogOssBrokerEndToEndTests()
    {
        Directory.CreateDirectory(PactPaths.BrokerDemoPactDirectory);

        var config = new PactConfig
        {
            PactDir = PactPaths.BrokerDemoPactDirectory,
            Outputters = [new ConsolePactOutput()],
            LogLevel = PactLogLevel.Information
        };

        _pact = Pact
            .V4(PactPaths.HttpConsumerName, PactPaths.HttpProviderName, config)
            .WithHttpInteractions();
    }

    public async ValueTask InitializeAsync() => await _host.StartAsync();

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    [Fact]
    public async Task Publish_Then_Provider_Verifies_Against_OssBroker()
    {
        var cancellationToken = Xunit.TestContext.Current.CancellationToken;

        if (!await PactBrokerSettings.IsBrokerAvailableAsync(cancellationToken: cancellationToken))
        {
            Assert.Skip(
                $"OSS Pact Broker is not reachable at '{PactBrokerSettings.EffectiveBaseUri}'. " +
                "Start it with: docker compose -f tests/Catalog.ContractTests/broker/docker-compose.yml up -d");
        }

        var example = CatalogPactBodies.ExampleItem();
        var expected = CatalogPactBodies.Like(example);

        _pact
            .UponReceiving(CatalogPactGlossary.Interactions.GetCatalogItem1OssBroker)
            .Given(
                CatalogPactGlossary.States.CatalogItemExists,
                new Dictionary<string, string> { [CatalogPactGlossary.StateParams.Id] = example.Id.ToString() })
            .WithCatalogJsonGet(CatalogApiRoutes.ItemByIdAbsolute(example.Id))
            .WillRespond()
            .WithCatalogJsonResponse()
            .WithJsonBody(expected);

        await _pact.VerifyAsync(async ctx =>
        {
            var catalog = CreateCatalogService(ctx.MockServerUri);
            var item = await catalog.GetCatalogItem(example.Id);

            Assert.NotNull(item);
            Assert.Equal(example.Id, item.Id);
            Assert.Equal(example.Name, item.Name);
        });

        await PactBrokerSettings.PublishPactAsync(
            new FileInfo(PactPaths.BrokerDemoHttpPactFilePath),
            cancellationToken: cancellationToken);

        await PactBrokerSettings.WaitForPublishedPactAsync(cancellationToken: cancellationToken);

        var verifierConfig = new PactVerifierConfig
        {
            Outputters = new List<IOutput>
            {
                new ConsolePactOutput()
            },
            LogLevel = PactLogLevel.Information
        };

        using var verifier = new PactVerifier(PactPaths.HttpProviderName, verifierConfig);

        PactBrokerSettings
            .ConfigureBrokerSource(verifier.WithHttpEndpoint(_host.ServerUri))
            .WithProviderStateUrl(new Uri(_host.ServerUri, "/provider-states"))
            .Verify();
    }

    private static CatalogService CreateCatalogService(Uri mockServerUri)
    {
        var handler = new ApiVersionHandler(new QueryStringApiVersionWriter(), new ApiVersion(2, 0))
        {
            InnerHandler = new HttpClientHandler()
        };

        var httpClient = new HttpClient(handler)
        {
            BaseAddress = mockServerUri
        };
        httpClient.DefaultRequestHeaders.Accept.Add(
            new MediaTypeWithQualityHeaderValue(CatalogPactHttpDefaults.ApplicationJson));

        return new CatalogService(httpClient);
    }
}
