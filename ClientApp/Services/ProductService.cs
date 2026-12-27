using System.Net.Http.Json;
using System.Text.Json;
using InventoryHub.Shared.Models;

namespace ClientApp.Services;

public sealed class ProductService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _configuration;
    private readonly SemaphoreSlim _requestLock = new(1, 1);

    private Product[]? _cachedProducts;
    private DateTimeOffset? _cacheExpiresAt;
    private Task<ProductLoadResult>? _inFlightRequest;

    public ProductService(IHttpClientFactory httpClientFactory, IConfiguration configuration)
    {
        _httpClientFactory = httpClientFactory;
        _configuration = configuration;
    }

    public bool HasValidCache => TryGetCachedProducts(out _);

    public async Task<ProductLoadResult> GetProductsAsync(bool forceRefresh = false)
    {
        if (!forceRefresh && TryGetCachedProducts(out var cachedProducts))
        {
            return ProductLoadResult.Success(cachedProducts);
        }

        Task<ProductLoadResult> requestTask;

        await _requestLock.WaitAsync();
        try
        {
            if (!forceRefresh && TryGetCachedProducts(out cachedProducts))
            {
                return ProductLoadResult.Success(cachedProducts);
            }

            if (_inFlightRequest is not null)
            {
                requestTask = _inFlightRequest;
            }
            else
            {
                requestTask = FetchProductsAsync();
                _inFlightRequest = requestTask;
            }
        }
        finally
        {
            _requestLock.Release();
        }

        try
        {
            return await requestTask;
        }
        finally
        {
            await _requestLock.WaitAsync();
            try
            {
                if (ReferenceEquals(_inFlightRequest, requestTask))
                {
                    _inFlightRequest = null;
                }
            }
            finally
            {
                _requestLock.Release();
            }
        }
    }

    private bool TryGetCachedProducts(out Product[] products)
    {
        if (_cachedProducts is not null && _cacheExpiresAt is not null && DateTimeOffset.UtcNow < _cacheExpiresAt)
        {
            products = _cachedProducts;
            return true;
        }

        products = [];
        return false;
    }

    private async Task<ProductLoadResult> FetchProductsAsync()
    {
        var productListRoute = _configuration["ProductListRoute"];
        if (string.IsNullOrWhiteSpace(productListRoute))
        {
            return ProductLoadResult.Failure("The product API route is missing from application settings.");
        }

        var httpClient = _httpClientFactory.CreateClient("InventoryApi");

        try
        {
            using var response = await httpClient.GetAsync(productListRoute);

            if (!response.IsSuccessStatusCode)
            {
                return ProductLoadResult.Failure($"The product API returned an error ({(int)response.StatusCode}). Please try again later.");
            }

            var products = await response.Content.ReadFromJsonAsync<Product[]>(JsonOptions);
            if (products is null)
            {
                return ProductLoadResult.Failure("The product API returned data that could not be read.");
            }

            CacheSuccessfulResponse(products);
            return ProductLoadResult.Success(products);
        }
        catch (TaskCanceledException)
        {
            return ProductLoadResult.Failure("The product request timed out. Please check your connection and try again.");
        }
        catch (HttpRequestException)
        {
            return ProductLoadResult.Failure("The product API is unavailable. Make sure ServerApp is running and try again.");
        }
        catch (JsonException)
        {
            return ProductLoadResult.Failure("The product API returned data that could not be read.");
        }
        catch (NotSupportedException)
        {
            return ProductLoadResult.Failure("The product API returned data that could not be read.");
        }
    }

    private void CacheSuccessfulResponse(Product[] products)
    {
        var cacheSeconds = _configuration.GetValue("ProductCacheSeconds", 60);
        if (cacheSeconds <= 0)
        {
            _cachedProducts = null;
            _cacheExpiresAt = null;
            return;
        }

        _cachedProducts = products;
        _cacheExpiresAt = DateTimeOffset.UtcNow.AddSeconds(cacheSeconds);
    }
}

public sealed class ProductLoadResult
{
    public Product[] Products { get; init; } = [];

    public string? ErrorMessage { get; init; }

    public bool IsSuccess => string.IsNullOrWhiteSpace(ErrorMessage);

    public static ProductLoadResult Success(Product[] products) => new()
    {
        Products = products
    };

    public static ProductLoadResult Failure(string errorMessage) => new()
    {
        ErrorMessage = errorMessage
    };
}
