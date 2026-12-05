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
/// Simple Pact consumer demo: WebApp <see cref="CatalogService"/> vs Catalog.API.
/// Inline <c>UponReceiving</c>/<c>Given</c> strings and matchers on purpose (easy to read).
/// Paths/queries use <see cref="CatalogApiRoutes"/>. See <see cref="CatalogServiceConsumerSharedHelpersTests"/>
/// for the shared-library helpers style, and <see cref="CatalogServiceConsumerDtoMatcherTests"/> for DTO matchers.
/// </summary>
public sealed class CatalogServiceConsumerTests
{
    private static readonly object PactFileGate = new();
    private static bool _httpPactCleared;
    private readonly IPactBuilderV4 _pact;

    public CatalogServiceConsumerTests()
    {
        Directory.CreateDirectory(PactPaths.PactDirectory);
        // Demo-only: clear once so old local interactions are not merged back in.
        lock (PactFileGate)
        {
            if (!_httpPactCleared)
            {
                if (File.Exists(PactPaths.HttpPactFilePath))
                {
                    File.Delete(PactPaths.HttpPactFilePath);
                }

                _httpPactCleared = true;
            }
        }

        var config = new PactConfig
        {
            PactDir = PactPaths.PactDirectory,
            Outputters = [new ConsolePactOutput()],
            LogLevel = PactLogLevel.Information
        };

        _pact = Pact
            .V4(PactPaths.HttpConsumerName, PactPaths.HttpProviderName, config)
            .WithHttpInteractions();
    }

    [Fact]
    public async Task GetCatalogItem_WhenItemExists_ReturnsItemFieldsWebAppNeeds()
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
            .UponReceiving("a request for catalog item 1")
            .Given("catalog item exists", new Dictionary<string, string> { ["id"] = "1" })
            .WithRequest(HttpMethod.Get, CatalogApiRoutes.ItemByIdAbsolute(1))
            .WithQuery(CatalogApiRoutes.QueryApiVersion, "2.0")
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
    public async Task GetCatalogItem_WhenMissing_Returns404()
    {
        _pact
            .UponReceiving("a request for a missing catalog item")
            .Given("catalog item does not exist", new Dictionary<string, string> { ["id"] = "999" })
            .WithRequest(HttpMethod.Get, CatalogApiRoutes.ItemByIdAbsolute(999))
            .WithQuery(CatalogApiRoutes.QueryApiVersion, "2.0")
            .WithHeader("Accept", "application/json")
            .WillRespond()
            .WithStatus(HttpStatusCode.NotFound);

        await _pact.VerifyAsync(async ctx =>
        {
            var catalog = CreateCatalogService(ctx.MockServerUri);
            var ex = await Assert.ThrowsAsync<HttpRequestException>(() => catalog.GetCatalogItem(999));
            Assert.Equal(HttpStatusCode.NotFound, ex.StatusCode);
        });
    }

    [Fact]
    public async Task GetCatalogItems_WithPagingAndBrandFilter_ReturnsMinOneMatchingItem()
    {
        var exampleItem = new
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

        var expected = new
        {
            pageIndex = Match.Integer(0),
            pageSize = Match.Integer(10),
            count = Match.Integer(1),
            data = Match.MinType(exampleItem, 1)
        };

        _pact
            .UponReceiving("a paged request for catalog items filtered by brand")
            .Given("catalog items exist for brand", new Dictionary<string, string> { ["brandId"] = "1" })
            .WithRequest(HttpMethod.Get, CatalogApiRoutes.ItemsAbsolute())
            .WithQuery(CatalogApiRoutes.QueryApiVersion, "2.0")
            .WithQuery(CatalogApiRoutes.QueryPageIndex, "0")
            .WithQuery(CatalogApiRoutes.QueryPageSize, "10")
            .WithQuery(CatalogApiRoutes.QueryBrand, "1")
            .WithHeader("Accept", "application/json")
            .WillRespond()
            .WithStatus(HttpStatusCode.OK)
            .WithHeader("Content-Type", "application/json; charset=utf-8")
            .WithJsonBody(expected);

        await _pact.VerifyAsync(async ctx =>
        {
            var catalog = CreateCatalogService(ctx.MockServerUri);
            var result = await catalog.GetCatalogItems(pageIndex: 0, pageSize: 10, brand: 1, type: null);

            Assert.Equal(0, result.PageIndex);
            Assert.Equal(10, result.PageSize);
            Assert.True(result.Count >= 1);
            Assert.NotEmpty(result.Data);
            Assert.All(result.Data, item => Assert.Equal(1, item.CatalogBrandId));
        });
    }

    [Fact]
    public async Task GetCatalogItemsByIds_ReturnsMatchingItems()
    {
        var exampleItem = new
        {
            id = Match.Integer(1),
            name = Match.Type(".NET Bot Black Hoodie"),
            description = Match.Type("desc"),
            price = Match.Decimal(19.50m),
            catalogBrandId = Match.Integer(1),
            catalogTypeId = Match.Integer(1),
            catalogBrand = new { id = Match.Integer(1), brand = Match.Type(".NET") },
            catalogType = new { id = Match.Integer(1), type = Match.Type("T-Shirt") }
        };

        _pact
            .UponReceiving("a batch request for catalog items by ids")
            .Given("catalog items exist for ids", new Dictionary<string, string> { ["ids"] = "1,2" })
            .WithRequest(HttpMethod.Get, CatalogApiRoutes.ItemsByIdsAbsolute())
            .WithQuery(CatalogApiRoutes.QueryApiVersion, "2.0")
            .WithQuery(CatalogApiRoutes.QueryIds, "1")
            .WithQuery(CatalogApiRoutes.QueryIds, "2")
            .WithHeader("Accept", "application/json")
            .WillRespond()
            .WithStatus(HttpStatusCode.OK)
            .WithHeader("Content-Type", "application/json; charset=utf-8")
            .WithJsonBody(Match.MinType(exampleItem, 1));

        await _pact.VerifyAsync(async ctx =>
        {
            var catalog = CreateCatalogService(ctx.MockServerUri);
            var items = await catalog.GetCatalogItems([1, 2]);

            Assert.NotEmpty(items);
            Assert.Contains(items, i => i.Id == 1);
        });
    }

    [Fact]
    public async Task GetBrands_WhenBrandsExist_ReturnsBrandList()
    {
        var expected = Match.MinType(new { id = Match.Integer(1), brand = Match.Type(".NET") }, 1);

        _pact
            .UponReceiving("a request for catalog brands")
            .Given("catalog brands exist")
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
            Assert.Contains(brands, b => b.Brand == ".NET");
        });
    }

    [Fact]
    public async Task GetBrands_WhenNoneExist_ReturnsEmptyArray()
    {
        _pact
            .UponReceiving("a request for catalog brands when none exist")
            .Given("no catalog brands exist")
            .WithRequest(HttpMethod.Get, CatalogApiRoutes.BrandsAbsolute())
            .WithQuery(CatalogApiRoutes.QueryApiVersion, "2.0")
            .WithHeader("Accept", "application/json")
            .WillRespond()
            .WithStatus(HttpStatusCode.OK)
            .WithHeader("Content-Type", "application/json; charset=utf-8")
            .WithJsonBody(Array.Empty<object>());

        await _pact.VerifyAsync(async ctx =>
        {
            var catalog = CreateCatalogService(ctx.MockServerUri);
            var brands = (await catalog.GetBrands()).ToList();
            Assert.Empty(brands);
        });
    }

    [Fact]
    public async Task GetCatalogItem_WithBearerToken_AcceptsAuthorizationHeader()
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
            .UponReceiving("an authenticated request for catalog item 1")
            .Given("catalog item exists", new Dictionary<string, string> { ["id"] = "1" })
            .WithRequest(HttpMethod.Get, CatalogApiRoutes.ItemByIdAbsolute(1))
            .WithQuery(CatalogApiRoutes.QueryApiVersion, "2.0")
            .WithHeader("Accept", "application/json")
            .WithHeader("Authorization", Match.Regex("Bearer demo-token", "^Bearer .+"))
            .WillRespond()
            .WithStatus(HttpStatusCode.OK)
            .WithHeader("Content-Type", "application/json; charset=utf-8")
            .WithJsonBody(expected);

        await _pact.VerifyAsync(async ctx =>
        {
            var catalog = CreateCatalogService(ctx.MockServerUri, bearerToken: "demo-token");
            var item = await catalog.GetCatalogItem(1);
            Assert.NotNull(item);
            Assert.Equal(1, item.Id);
        });
    }

    private static CatalogService CreateCatalogService(Uri mockServerUri, string? bearerToken = null)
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

        if (bearerToken is not null)
        {
            httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", bearerToken);
        }

        return new CatalogService(httpClient);
    }
}
