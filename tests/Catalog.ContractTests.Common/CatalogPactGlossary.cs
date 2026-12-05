namespace eShop.Catalog.ContractTests.Common;

/// <summary>
/// Shared Pact vocabulary for WebApp ↔ Catalog.API (and messaging).
/// Consumer <c>Given</c>/<c>UponReceiving</c> and provider state handlers should use these
/// so names stay in sync across consumer/provider test projects.
/// </summary>
public static class CatalogPactGlossary
{
    /// <summary>Provider state names (<c>Given(...)</c> / <c>/provider-states</c>).</summary>
    public static class States
    {
        public const string CatalogItemExists = "catalog item exists";
        public const string CatalogItemDoesNotExist = "catalog item does not exist";
        public const string CatalogItemsExistForBrand = "catalog items exist for brand";
        public const string CatalogItemsExistForIds = "catalog items exist for ids";
        public const string CatalogBrandsExist = "catalog brands exist";
        public const string NoCatalogBrandsExist = "no catalog brands exist";

        /// <summary>Legacy alias kept so older pact files still verify during local demos.</summary>
        public const string CatalogItemWithId1Exists = "catalog item with id 1 exists";
    }

    /// <summary>Provider-state parameter keys.</summary>
    public static class StateParams
    {
        public const string Id = "id";
        public const string BrandId = "brandId";
        public const string Ids = "ids";
    }

    /// <summary>HTTP interaction descriptions (<c>UponReceiving(...)</c>).</summary>
    public static class Interactions
    {
        public const string GetCatalogItem1 = "a request for catalog item 1";
        public const string GetCatalogItem1DtoMatchers = "a request for catalog item 1 using dto matchers";
        public const string GetCatalogItem1SharedHelpers = "a request for catalog item 1 using shared helpers";
        public const string GetCatalogItem1SharedHelpersAndDtoMatchers =
            "a request for catalog item 1 using shared helpers and dto matchers";
        public const string GetCatalogItem1OssBroker =
            "a request for catalog item 1 published via oss pact broker";
        public const string GetMissingCatalogItem = "a request for a missing catalog item";
        public const string GetCatalogItemsPagedByBrand = "a paged request for catalog items filtered by brand";
        public const string GetCatalogItemsByIds = "a batch request for catalog items by ids";
        public const string GetCatalogBrands = "a request for catalog brands";
        public const string GetCatalogBrandsDtoMatchers = "a request for catalog brands using dto matchers";
        public const string GetCatalogBrandsSharedHelpers = "a request for catalog brands using shared helpers";
        public const string GetCatalogBrandsWhenNoneExist = "a request for catalog brands when none exist";
        public const string GetCatalogItem1Authenticated = "an authenticated request for catalog item 1";
    }

    /// <summary>Message interaction descriptions (<c>ExpectsToReceive(...)</c> / scenario names).</summary>
    public static class Messages
    {
        public const string ProductPriceChanged = "a product price changed event";
    }
}
