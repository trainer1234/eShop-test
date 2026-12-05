using System.Web;

namespace eShop.WebAppComponents.Catalog;

/// <summary>
/// Shared Catalog HTTP paths and query names used by <see cref="Services.CatalogService"/>
/// and contract tests so renames stay in one place.
/// </summary>
public static class CatalogApiRoutes
{
    public const string Base = "api/catalog";

    public const string QueryPageIndex = "pageIndex";
    public const string QueryPageSize = "pageSize";
    public const string QueryBrand = "brand";
    public const string QueryType = "type";
    public const string QueryIds = "ids";
    public const string QueryText = "text";
    public const string QueryApiVersion = "api-version";

    public static string ItemsRelative() => $"{Base}/items";

    public static string ItemByIdRelative(int id) => $"{Base}/items/{id}";

    public static string ItemsByIdsRelative(IEnumerable<int> ids) =>
        $"{Base}/items/by?{string.Join("&", ids.Select(id => $"{QueryIds}={id}"))}";

    public static string BrandsRelative() => $"{Base}/catalogBrands";

    public static string TypesRelative() => $"{Base}/catalogTypes";

    public static string SemanticRelevanceRelative(int pageIndex, int pageSize, string text) =>
        $"{Base}/items/withsemanticrelevance?{QueryText}={HttpUtility.UrlEncode(text)}&{QueryPageIndex}={pageIndex}&{QueryPageSize}={pageSize}";

    public static string ItemsRelative(int pageIndex, int pageSize, int? brand, int? type)
    {
        var filterQs = string.Empty;

        if (type.HasValue)
        {
            filterQs += $"{QueryType}={type.Value}&";
        }

        if (brand.HasValue)
        {
            filterQs += $"{QueryBrand}={brand.Value}&";
        }

        return $"{Base}/items?{filterQs}{QueryPageIndex}={pageIndex}&{QueryPageSize}={pageSize}";
    }

    /// <summary>Absolute path for Pact request matching (leading slash).</summary>
    public static string ToAbsolute(string relativePath) =>
        relativePath.StartsWith('/') ? relativePath : "/" + relativePath;

    public static string ItemByIdAbsolute(int id) => ToAbsolute(ItemByIdRelative(id));

    public static string ItemsAbsolute() => ToAbsolute(ItemsRelative());

    public static string ItemsByIdsAbsolute() => ToAbsolute($"{Base}/items/by");

    public static string BrandsAbsolute() => ToAbsolute(BrandsRelative());
}
