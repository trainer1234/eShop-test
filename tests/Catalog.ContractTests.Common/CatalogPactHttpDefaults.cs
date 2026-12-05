namespace eShop.Catalog.ContractTests.Common;

/// <summary>Shared HTTP header/query values for Catalog.API contract interactions.</summary>
public static class CatalogPactHttpDefaults
{
    public const string ApiVersion = "2.0";

    public const string AcceptHeader = "Accept";
    public const string ContentTypeHeader = "Content-Type";
    public const string AuthorizationHeader = "Authorization";

    public const string ApplicationJson = "application/json";
    public const string ApplicationJsonUtf8 = "application/json; charset=utf-8";
}
