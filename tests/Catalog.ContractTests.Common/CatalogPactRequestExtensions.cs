using System.Net;
using eShop.WebAppComponents.Catalog;
using PactNet;

namespace eShop.Catalog.ContractTests.Common;

/// <summary>
/// Fluent helpers so Catalog HTTP interactions do not repeat Accept / api-version / Content-Type.
/// Path helpers still come from <see cref="CatalogApiRoutes"/> (shared with production clients).
/// </summary>
public static class CatalogPactRequestExtensions
{
    /// <summary>
    /// GET <paramref name="absolutePath"/> with Catalog <c>api-version</c> + <c>Accept: application/json</c>,
    /// then optional extra query pairs (e.g. paging / filters).
    /// </summary>
    public static IRequestBuilderV4 WithCatalogJsonGet(
        this IRequestBuilderV4 builder,
        string absolutePath,
        params (string Name, string Value)[] queries)
    {
        builder = builder
            .WithRequest(HttpMethod.Get, absolutePath)
            .WithCatalogCommonHeaders();

        foreach (var (name, value) in queries)
        {
            builder = builder.WithQuery(name, value);
        }

        return builder;
    }

    /// <summary>Adds the shared Catalog request headers/queries (api-version + Accept).</summary>
    public static IRequestBuilderV4 WithCatalogCommonHeaders(this IRequestBuilderV4 builder) =>
        builder
            .WithQuery(CatalogApiRoutes.QueryApiVersion, CatalogPactHttpDefaults.ApiVersion)
            .WithHeader(CatalogPactHttpDefaults.AcceptHeader, CatalogPactHttpDefaults.ApplicationJson);

    /// <summary>JSON success/error response with the Catalog Content-Type used by the API.</summary>
    public static IResponseBuilderV4 WithCatalogJsonResponse(
        this IResponseBuilderV4 builder,
        HttpStatusCode status = HttpStatusCode.OK) =>
        builder
            .WithStatus(status)
            .WithHeader(CatalogPactHttpDefaults.ContentTypeHeader, CatalogPactHttpDefaults.ApplicationJsonUtf8);

    /// <summary>Convenience for 404 responses that still declare JSON Content-Type.</summary>
    public static IResponseBuilderV4 WithCatalogJsonNotFound(this IResponseBuilderV4 builder) =>
        builder.WithCatalogJsonResponse(HttpStatusCode.NotFound);
}
