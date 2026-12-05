using eShop.WebAppComponents.Catalog;
using PactNet.Matchers;

namespace eShop.Catalog.ContractTests.Consumer;

/// <summary>
/// DTO + matcher hybrid: example values come from consumer DTOs;
/// <see cref="Like(CatalogItem)"/> projects only contracted fields to <c>Match.*</c>.
/// Prefer this over <c>Match.Type(entireDto)</c>, which would also require <see cref="CatalogItem.PictureUrl"/>.
/// </summary>
internal static class CatalogPactBodies
{
    public static CatalogItem ExampleItem(
        int id = 1,
        string name = ".NET Bot Black Hoodie",
        string description = "A hoodie featuring the .NET Bot",
        decimal price = 19.5m,
        int brandId = 1,
        string brand = ".NET",
        int typeId = 1,
        string type = "T-Shirt") =>
        new(
            id,
            name,
            description,
            price,
            PictureUrl: string.Empty,
            brandId,
            new CatalogBrand(brandId, brand),
            typeId,
            new CatalogItemType(typeId, type));

    public static CatalogBrand ExampleBrand(int id = 1, string brand = ".NET") => new(id, brand);

    public static object Like(CatalogItem item) => new
    {
        id = Match.Integer(item.Id),
        name = Match.Type(item.Name),
        description = Match.Type(item.Description),
        price = Match.Decimal(item.Price),
        catalogBrandId = Match.Integer(item.CatalogBrandId),
        catalogTypeId = Match.Integer(item.CatalogTypeId),
        catalogBrand = Like(item.CatalogBrand),
        catalogType = Like(item.CatalogType)
    };

    public static object Like(CatalogBrand brand) => new
    {
        id = Match.Integer(brand.Id),
        brand = Match.Type(brand.Brand)
    };

    public static object Like(CatalogItemType type) => new
    {
        id = Match.Integer(type.Id),
        type = Match.Type(type.Type)
    };
}
