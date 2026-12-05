using System.Net;
using System.Net.Http.Headers;
using Asp.Versioning;
using Asp.Versioning.Http;
using eShop.WebAppComponents.Catalog;
using eShop.WebAppComponents.Services;
using PactNet;

namespace eShop.Catalog.ContractTests.Consumer;

/// <summary>
/// Same WebApp→Catalog HTTP boundary as <see cref="CatalogServiceConsumerTests"/>,
/// but bodies are built from consumer DTOs via <see cref="CatalogPactBodies.Like"/>.
/// Keep that file as the simple inline-matcher demo; use this file to show the hybrid approach.
/// </summary>
public sealed class CatalogServiceConsumerDtoMatcherTests
{
    private readonly IPactBuilderV4 _pact;

    public CatalogServiceConsumerDtoMatcherTests()
    {
        Directory.CreateDirectory(PactPaths.PactDirectory);

        var config = new PactConfig
        {
            PactDir = PactPaths.PactDirectory,
            Outputters = [new ConsolePactOutput()],
            LogLevel = PactLogLevel.Information
        };

        // Same consumer/provider names → interactions merge into the shared HTTP pact file.
        _pact = Pact
            .V4(PactPaths.HttpConsumerName, PactPaths.HttpProviderName, config)
            .WithHttpInteractions();
    }

    [Fact]
    public async Task GetCatalogItem_UsesDtoExamplesWithMatchers()
    {
        var example = CatalogPactBodies.ExampleItem();
        var expected = CatalogPactBodies.Like(example);

        _pact
            .UponReceiving(CatalogPactGlossary.Interactions.GetCatalogItem1DtoMatchers)
            .Given(CatalogPactGlossary.States.CatalogItemExists, new Dictionary<string, string> { [CatalogPactGlossary.StateParams.Id] = "1" })
            .WithRequest(HttpMethod.Get, CatalogApiRoutes.ItemByIdAbsolute(example.Id))
            .WithQuery(CatalogApiRoutes.QueryApiVersion, "2.0")
            .WithHeader("Accept", "application/json")
            .WillRespond()
            .WithStatus(HttpStatusCode.OK)
            .WithHeader("Content-Type", "application/json; charset=utf-8")
            .WithJsonBody(expected);

        await _pact.VerifyAsync(async ctx =>
        {
            var catalog = CreateCatalogService(ctx.MockServerUri);
            var item = await catalog.GetCatalogItem(example.Id);

            Assert.NotNull(item);
            Assert.Equal(example.Id, item.Id);
            Assert.Equal(example.Name, item.Name);
            Assert.Equal(example.CatalogBrand.Brand, item.CatalogBrand.Brand);
        });
    }

    [Fact]
    public async Task GetBrands_UsesDtoExamplesWithMatchers()
    {
        var example = CatalogPactBodies.ExampleBrand();
        var expected = MatchMinBrand(example);

        _pact
            .UponReceiving(CatalogPactGlossary.Interactions.GetCatalogBrandsDtoMatchers)
            .Given(CatalogPactGlossary.States.CatalogBrandsExist)
            .WithRequest(HttpMethod.Get, CatalogApiRoutes.BrandsAbsolute())
            .WithQuery(CatalogApiRoutes.QueryApiVersion, "2.0")
            .WithHeader("Accept", "application/json")
            .WillRespond()
            .WithStatus(HttpStatusCode.OK)
            .WithHeader("Content-Type", "application/json; charset=utf-8")
            .WithJsonBody(expected);

        await _pact.VerifyAsync(async ctx =>
        {
            var catalog = CreateCatalogService(ctx.MockServerUri);
            var brands = (await catalog.GetBrands()).ToList();

            Assert.NotEmpty(brands);
            Assert.Contains(brands, b => b.Brand == example.Brand);
        });
    }

    private static object MatchMinBrand(CatalogBrand example) =>
        PactNet.Matchers.Match.MinType(CatalogPactBodies.Like(example), min: 1);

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
        httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        return new CatalogService(httpClient);
    }
}
