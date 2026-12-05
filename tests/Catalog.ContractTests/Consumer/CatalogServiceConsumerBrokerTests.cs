using System.Net.Http.Headers;
using Asp.Versioning;
using Asp.Versioning.Http;
using eShop.WebAppComponents.Catalog;
using eShop.WebAppComponents.Services;
using PactNet;

namespace eShop.Catalog.ContractTests.Consumer;

/// <summary>
/// OSS Pact Broker consumer demo: generate a small WebApp→Catalog.API pact, then publish it
/// to the local broker (Docker Compose under <c>broker/</c>).
/// Skips when the broker is not reachable. Keep file-based demos in the other consumer classes.
/// </summary>
public sealed class CatalogServiceConsumerBrokerTests
{
    private readonly IPactBuilderV4 _pact;

    public CatalogServiceConsumerBrokerTests()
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

    [Fact]
    public async Task GetCatalogItem_PublishesPactToOssBroker()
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
