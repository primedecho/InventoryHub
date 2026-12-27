using InventoryHub.Shared.Models;
using Microsoft.Extensions.Caching.Memory;

namespace ServerApp.Services;

public sealed class ProductCacheService
{
    public const string CacheKey = "product-list";

    private readonly IMemoryCache _cache;
    private readonly ProductCatalog _catalog;
    private readonly IConfiguration _configuration;
    private readonly ILogger<ProductCacheService> _logger;

    public ProductCacheService(
        IMemoryCache cache,
        ProductCatalog catalog,
        IConfiguration configuration,
        ILogger<ProductCacheService> logger)
    {
        _cache = cache;
        _catalog = catalog;
        _configuration = configuration;
        _logger = logger;
    }

    public Product[] GetProducts(out bool cacheHit)
    {
        if (_cache.TryGetValue(CacheKey, out Product[]? cachedProducts) && cachedProducts is not null)
        {
            cacheHit = true;
            _logger.LogInformation("Product cache HIT for {CacheKey}.", CacheKey);
            return cachedProducts;
        }

        cacheHit = false;
        _logger.LogInformation("Product cache MISS for {CacheKey}.", CacheKey);

        var products = _catalog.GetProducts();
        CacheSuccessfulResponse(products);
        return products;
    }

    public void Invalidate()
    {
        _cache.Remove(CacheKey);
        _logger.LogInformation("Product cache invalidated for {CacheKey}.", CacheKey);
    }

    private void CacheSuccessfulResponse(Product[] products)
    {
        var cacheSeconds = _configuration.GetValue("ProductCacheSeconds", 30);
        if (cacheSeconds <= 0)
        {
            return;
        }

        _cache.Set(
            CacheKey,
            products,
            new MemoryCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(cacheSeconds)
            });
    }
}
