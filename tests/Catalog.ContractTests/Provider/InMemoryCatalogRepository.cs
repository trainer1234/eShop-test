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

    public void SeedItem(int id)
    {
        Reset();
        EnsureBrandAndType();
        _items.Add(CreateItem(id, ".NET Bot Black Hoodie", 19.5m));
    }

    public void SeedItemsForBrand(int brandId)
    {
        Reset();
        EnsureBrandAndType();
        _items.Add(CreateItem(1, ".NET Bot Black Hoodie", 19.5m, brandId));
        _items.Add(CreateItem(2, ".NET Black & White Mug", 8.5m, brandId));
    }

    public void SeedItemsForIds(IEnumerable<int> ids)
    {
        Reset();
        EnsureBrandAndType();
        foreach (var id in ids)
        {
            // Non-integer prices so JSON decimals satisfy Match.Decimal in the pact.
            _items.Add(CreateItem(id, $"Catalog item {id}", 10.5m + id));
        }
    }

    public void SeedBrands()
    {
        Reset();
        _brands.Add(new CatalogBrand(".NET") { Id = 1 });
        _brands.Add(new CatalogBrand("Other") { Id = 2 });
    }

    public void SeedEmpty() => Reset();

    public Task<PaginatedItems<CatalogItem>> GetItemsAsync(
        int pageIndex, int pageSize, string? name, int? type, int? brand, CancellationToken cancellationToken = default)
    {
        IEnumerable<CatalogItem> query = _items;

        if (name is not null)
        {
            query = query.Where(item => item.Name.StartsWith(name, StringComparison.Ordinal));
        }

        if (type is not null)
        {
            query = query.Where(item => item.CatalogTypeId == type);
        }

        if (brand is not null)
        {
            query = query.Where(item => item.CatalogBrandId == brand);
        }

        var filtered = query.OrderBy(item => item.Name).ToList();
        var page = filtered.Skip(pageSize * pageIndex).Take(pageSize).ToList();
        return Task.FromResult(new PaginatedItems<CatalogItem>(pageIndex, pageSize, filtered.Count, page));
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

    private void EnsureBrandAndType()
    {
        if (_brands.Count == 0)
        {
            _brands.Add(new CatalogBrand(".NET") { Id = 1 });
        }

        if (_types.Count == 0)
        {
            _types.Add(new CatalogType("T-Shirt") { Id = 1 });
        }
    }

    private CatalogItem CreateItem(int id, string name, decimal price, int brandId = 1)
    {
        var brand = _brands.Single(b => b.Id == brandId);
        var type = _types[0];
        return new CatalogItem(name)
        {
            Id = id,
            Description = id == 1 ? "A hoodie featuring the .NET Bot" : $"Description for {name}",
            Price = price,
            PictureFileName = $"{id}.webp",
            CatalogBrandId = brand.Id,
            CatalogBrand = brand,
            CatalogTypeId = type.Id,
            CatalogType = type,
            AvailableStock = 100
        };
    }
}
