using System.Net;
using System.Net.Http.Headers;
using Asp.Versioning;
using Asp.Versioning.Http;
using eShop.WebAppComponents.Catalog;
using eShop.WebAppComponents.Services;
using PactNet;
using PactNet.Matchers;

namespace eShop.Catalog.ContractTests.Consumer;

/// <summary>
/// Consumer-driven contract tests: WebApp's <see cref="CatalogService"/> declares
/// what it needs from Catalog.API. Passing tests write a pact JSON file.
/// </summary>
public sealed class CatalogServiceConsumerTests
{
    private readonly IPactBuilderV4 _pact;

    public CatalogServiceConsumerTests()
    {
        Directory.CreateDirectory(PactPaths.PactDirectory);

        var config = new PactConfig
        {
            PactDir = PactPaths.PactDirectory,
            Outputters = [new ConsolePactOutput()],
            LogLevel = PactLogLevel.Information
        };

        _pact = Pact
            .V4(PactPaths.ConsumerName, PactPaths.ProviderName, config)
            .WithHttpInteractions();
    }

    [Fact]
    public async Task GetCatalogItem_WhenItemExists_ReturnsItemFieldsWebAppNeeds()
    {
        var expected = new
        {
            id = 1,
            name = ".NET Bot Black Hoodie",
            description = Match.Type("A hoodie featuring the .NET Bot"),
            price = 19.5,
            catalogBrandId = 1,
            catalogTypeId = 1,
            catalogBrand = new { id = 1, brand = ".NET" },
            catalogType = new { id = 1, type = "T-Shirt" }
        };

        _pact
            .UponReceiving("a request for catalog item 1")
            .Given("catalog item with id 1 exists")
            .WithRequest(HttpMethod.Get, "/api/catalog/items/1")
            .WithQuery("api-version", "2.0")
            .WithHeader("Accept", "application/json")
            .WillRespond()
            .WithStatus(HttpStatusCode.OK)
            .WithHeader("Content-Type", "application/json; charset=utf-8")
            .WithJsonBody(expected);

        await _pact.VerifyAsync(async ctx =>
        {
            var catalog = CreateCatalogService(ctx.MockServerUri);
            var item = await catalog.GetCatalogItem(1);

            Assert.NotNull(item);
            Assert.Equal(1, item.Id);
            Assert.Equal(".NET Bot Black Hoodie", item.Name);
            Assert.Equal(1, item.CatalogBrandId);
            Assert.Equal(".NET", item.CatalogBrand.Brand);
        });
    }

    [Fact]
    public async Task GetBrands_WhenBrandsExist_ReturnsBrandList()
    {
        var expected = new[]
        {
            new { id = 1, brand = ".NET" },
            new { id = 2, brand = "Other" }
        };

        _pact
            .UponReceiving("a request for catalog brands")
            .Given("catalog brands exist")
            .WithRequest(HttpMethod.Get, "/api/catalog/catalogBrands")
            .WithQuery("api-version", "2.0")
            .WithHeader("Accept", "application/json")
            .WillRespond()
            .WithStatus(HttpStatusCode.OK)
            .WithHeader("Content-Type", "application/json; charset=utf-8")
            .WithJsonBody(expected);

        await _pact.VerifyAsync(async ctx =>
        {
            var catalog = CreateCatalogService(ctx.MockServerUri);
            var brands = (await catalog.GetBrands()).ToList();

            Assert.Equal(2, brands.Count);
            Assert.Contains(brands, b => b is CatalogBrand(1, ".NET"));
            Assert.Contains(brands, b => b is CatalogBrand(2, "Other"));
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
        httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        return new CatalogService(httpClient);
    }
}
