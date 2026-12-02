using eShop.Catalog.API.Infrastructure.Repositories;
using eShop.Catalog.API.Model;
using Pgvector;

namespace eShop.Catalog.ContractTests.Provider;

/// <summary>
/// Tiny in-memory repository so provider verification does not need PostgreSQL.
/// </summary>
internal sealed class InMemoryCatalogRepository : ICatalogRepository
{
    private readonly List<CatalogItem> _items = [];
    private readonly List<CatalogBrand> _brands = [];
    private readonly List<CatalogType> _types = [];

    public void Reset()
    {
        _items.Clear();
        _brands.Clear();
        _types.Clear();
    }

    public void SeedItemWithId1()
    {
        Reset();

        var brand = new CatalogBrand(".NET") { Id = 1 };
        var type = new CatalogType("T-Shirt") { Id = 1 };
        _brands.Add(brand);
        _types.Add(type);
        _items.Add(new CatalogItem(".NET Bot Black Hoodie")
        {
            Id = 1,
            Description = "A hoodie featuring the .NET Bot",
            Price = 19.5m,
            PictureFileName = "1.webp",
            CatalogBrandId = 1,
            CatalogBrand = brand,
            CatalogTypeId = 1,
            CatalogType = type,
            AvailableStock = 100
        });
    }

    public void SeedBrands()
    {
        Reset();
        _brands.Add(new CatalogBrand(".NET") { Id = 1 });
        _brands.Add(new CatalogBrand("Other") { Id = 2 });
    }

    public Task<PaginatedItems<CatalogItem>> GetItemsAsync(
        int pageIndex, int pageSize, string? name, int? type, int? brand, CancellationToken cancellationToken = default)
    {
        var page = _items.Skip(pageSize * pageIndex).Take(pageSize).ToList();
        return Task.FromResult(new PaginatedItems<CatalogItem>(pageIndex, pageSize, _items.Count, page));
    }

    public Task<List<CatalogItem>> GetItemsByIdsAsync(int[] ids, CancellationToken cancellationToken = default) =>
        Task.FromResult(_items.Where(i => ids.Contains(i.Id)).ToList());

    public Task<CatalogItem?> GetItemByIdAsync(int id, bool includeBrand = false, CancellationToken cancellationToken = default) =>
        Task.FromResult(_items.SingleOrDefault(i => i.Id == id));

    public Task<List<CatalogType>> GetTypesAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(_types.ToList());

    public Task<List<CatalogBrand>> GetBrandsAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(_brands.ToList());

    public Task<List<CatalogItem>> GetItemsBySemanticRelevanceAsync(
        Vector vector, int pageIndex, int pageSize, CancellationToken cancellationToken = default) =>
        Task.FromResult(_items.Skip(pageSize * pageIndex).Take(pageSize).ToList());

    public Task<List<(CatalogItem Item, double Distance)>> GetItemsBySemanticRelevanceWithDistanceAsync(
        Vector vector, int pageIndex, int pageSize, CancellationToken cancellationToken = default) =>
        Task.FromResult(_items
            .Skip(pageSize * pageIndex)
            .Take(pageSize)
            .Select(item => (item, 0d))
            .ToList());

    public Task<long> GetItemsCountAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult((long)_items.Count);

    public Task AddAsync(CatalogItem item, CancellationToken cancellationToken = default)
    {
        _items.Add(item);
        return Task.CompletedTask;
    }

    public void Remove(CatalogItem item) => _items.RemoveAll(i => i.Id == item.Id);

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
}
