using System.Net.Http.Headers;
using Asp.Versioning;
using Asp.Versioning.Http;
using eShop.WebAppComponents.Catalog;
using eShop.WebAppComponents.Services;
using PactNet;
using PactNet.Matchers;

namespace eShop.Catalog.ContractTests.Consumer;

/// <summary>
/// Same WebApp→Catalog HTTP boundary, written against
/// <c>Catalog.ContractTests.Common</c> (glossary, builder factory, request/response helpers).
/// Keep <see cref="CatalogServiceConsumerTests"/> as the verbose inline demo.
/// </summary>
public sealed class CatalogServiceConsumerSharedHelpersTests
{
    private readonly IPactBuilderV4 _pact = CatalogPactBuilderFactory.CreateHttpConsumer();

    [Fact]
    public async Task GetCatalogItem_UsesSharedRequestHelpers()
    {
        var expected = new
        {
            id = Match.Integer(1),
            name = Match.Type(".NET Bot Black Hoodie"),
            description = Match.Type("A hoodie featuring the .NET Bot"),
            price = Match.Decimal(19.5m),
            catalogBrandId = Match.Integer(1),
            catalogTypeId = Match.Integer(1),
            catalogBrand = new { id = Match.Integer(1), brand = Match.Type(".NET") },
            catalogType = new { id = Match.Integer(1), type = Match.Type("T-Shirt") }
        };

        _pact
            .UponReceiving(CatalogPactGlossary.Interactions.GetCatalogItem1SharedHelpers)
            .Given(
                CatalogPactGlossary.States.CatalogItemExists,
                new Dictionary<string, string> { [CatalogPactGlossary.StateParams.Id] = "1" })
            .WithCatalogJsonGet(CatalogApiRoutes.ItemByIdAbsolute(1))
            .WillRespond()
            .WithCatalogJsonResponse()
            .WithJsonBody(expected);

        await _pact.VerifyAsync(async ctx =>
        {
            var catalog = CreateCatalogService(ctx.MockServerUri);
            var item = await catalog.GetCatalogItem(1);

            Assert.NotNull(item);
            Assert.Equal(1, item.Id);
            Assert.Equal(".NET Bot Black Hoodie", item.Name);
        });
    }

    [Fact]
    public async Task GetCatalogItem_UsesSharedHelpersAndDtoMatchers()
    {
        var example = CatalogPactBodies.ExampleItem();
        var expected = CatalogPactBodies.Like(example);

        _pact
            .UponReceiving(CatalogPactGlossary.Interactions.GetCatalogItem1SharedHelpersAndDtoMatchers)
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
            Assert.Equal(example.CatalogBrand.Brand, item.CatalogBrand.Brand);
        });
    }

    [Fact]
    public async Task GetBrands_UsesSharedRequestHelpers()
    {
        var expected = Match.MinType(
            new
            {
                id = Match.Integer(1),
                brand = Match.Type(".NET")
            },
            min: 1);

        _pact
            .UponReceiving(CatalogPactGlossary.Interactions.GetCatalogBrandsSharedHelpers)
            .Given(CatalogPactGlossary.States.CatalogBrandsExist)
            .WithCatalogJsonGet(CatalogApiRoutes.BrandsAbsolute())
            .WillRespond()
            .WithCatalogJsonResponse()
            .WithJsonBody(expected);

        await _pact.VerifyAsync(async ctx =>
        {
            var catalog = CreateCatalogService(ctx.MockServerUri);
            var brands = (await catalog.GetBrands()).ToList();

            Assert.NotEmpty(brands);
            Assert.Contains(brands, b => b.Brand == ".NET");
        });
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
