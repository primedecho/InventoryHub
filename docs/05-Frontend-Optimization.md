# Frontend optimization

Activity 4 reduces redundant product API calls in ClientApp. Product retrieval now goes through a dedicated `ProductService` registered with dependency injection.

## What was inefficient

`FetchProducts.razor` previously created an HTTP client, requested `/api/productlist`, and deserialized the JSON in `OnInitializedAsync`. Blazor creates a new page instance each time the user navigates to `/fetchproducts`, so every visit repeated the same HTTP request and deserialization.

The page also had no shared in-flight request. Two overlapping loads could call the API at the same time.

## ProductService

`ClientApp/Services/ProductService.cs` now owns:

- The named `InventoryApi` HTTP client
- The configured product route
- JSON deserialization
- Success and error results
- The in-memory product cache

`Program.cs` registers the service with:

```csharp
builder.Services.AddScoped<ProductService>();
```

In Blazor WebAssembly, a scoped service lives for the browser session. That allows the cache to survive navigation away from the Products page.

`FetchProducts.razor` only asks the service for data and renders loading, error, empty, or table states.

## Cache behavior

Successful product arrays are cached for `ProductCacheSeconds`. The default is 60 seconds in `wwwroot/appsettings.json` and `wwwroot/appsettings.Development.json`.

| Situation | Behavior |
| --- | --- |
| First visit | Calls the API, deserializes JSON, stores the successful result |
| Later visit within 60 seconds | Reuses the cached products and skips the HTTP request |
| Cache expired | Calls the API again |
| Refresh button | Forces a new request even if the cache is still valid |
| Failed HTTP response, timeout, unavailable server, or invalid JSON | Returns an error and does **not** store that failure as a successful product list |
| Overlapping requests | Share one in-flight task instead of starting duplicate calls |

A failed refresh does not write an error into the success cache. After ServerApp was restarted, returning to the Products page loaded the inventory again.

## Measurements

Both applications ran with the HTTPS launch profiles on 27 December 2026. Request counts were measured in the browser by recording `/api/productlist` resource entries and wrapping `fetch`.

The test sequence was:

1. Open `/fetchproducts`
2. Navigate to Home
3. Return to Products
4. Navigate to Home
5. Return to Products

| Version | Product page visits | `/api/productlist` requests |
| --- | --- | --- |
| Before optimization | 3 | 3 |
| After optimization | 3 | 1 |
| After optimization + Refresh | 3 visits and 1 refresh | 2 |

The Refresh button produced one additional request and redisplayed Laptop and Headphones.

## Loading and error handling

The page still shows:

- `Loading products...` when a network request is required
- The product table when data is available
- The previous user-friendly error messages for failed responses, timeouts, unavailable servers, and unreadable JSON

When valid cached data exists, the page can render immediately without another loading cycle.
