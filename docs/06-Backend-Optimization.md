# Backend optimization

Activity 4 adds server-side caching for the product list and removes duplicated models and settings. The current catalog is small and already in memory, so the measured time savings are limited.

## What was repetitive

`GET /api/productlist` rebuilt the same successful response for every request. The product array itself was already static, but each call still went through the endpoint, serialization, and response pipeline. ClientApp and ServerApp also kept separate copies of the `Product` and `Category` models, and several settings were repeated in development configuration files.

## Caching strategy

ServerApp now uses ASP.NET Core `IMemoryCache`.

- `ProductCatalog` owns the in-memory sample data.
- `ProductCacheService` looks up the cache key `product-list`.
- A cache miss reads the catalog and stores the successful product array.
- A cache hit returns the stored array without rebuilding it.
- Expiration is absolute and controlled by `ProductCacheSeconds` in `ServerApp/appsettings.json`. The default is 30 seconds.
- Setting `ProductCacheSeconds` to `0` disables caching.

Failed responses are not cached. Unknown routes still return 404 and never write to the product cache. If product generation throws, the endpoint returns HTTP 500 and does not store an error payload as a successful list.

## Development verification

In Development, the endpoint adds an `X-Cache` header:

- `MISS` when the catalog is read and the cache is filled
- `HIT` when a cached array is reused

`ProductCacheService` also logs `Product cache HIT` or `Product cache MISS`.

Measured on 27 December 2026 with the default 30-second duration:

| Request | `X-Cache` |
| --- | --- |
| First request after startup | `MISS` |
| Immediate repeated requests | `HIT` |

Expiration was verified with a temporary `ProductCacheSeconds=2` process setting:

| Step | `X-Cache` |
| --- | --- |
| First request | `MISS` |
| Immediate repeat | `HIT` |
| Request after 3 seconds | `MISS` |
| Immediate repeat | `HIT` |

The committed configuration remains 30 seconds.

## Measured request times

Times are `curl` `time_total` values in seconds against `https://localhost:7200/api/productlist`.

Uncached baseline, after the first warm-up request:

| Request | Time |
| --- | --- |
| 1 | 0.072847 |
| 2 | 0.007025 |
| 3 | 0.006727 |
| 4 | 0.006303 |
| 5 | 0.005968 |
| 6 | 0.005853 |
| 7 | 0.006711 |
| 8 | 0.007032 |
| 9 | 0.006547 |
| 10 | 0.006134 |

Cached process, first request after startup:

| Request | `X-Cache` | Time |
| --- | --- | --- |
| 1 | `MISS` | 0.075409 |
| 2 | `HIT` | 0.007696 |
| 3 | `HIT` | 0.007269 |
| 4 | `HIT` | 0.006659 |
| 5 | `HIT` | 0.007384 |
| 6 | `HIT` | 0.006923 |
| 7 | `HIT` | 0.006084 |
| 8 | `HIT` | 0.006771 |
| 9 | `HIT` | 0.006434 |
| 10 | `HIT` | 0.006697 |

The first request in both runs is slower because of process and HTTPS warm-up. After warm-up, cached and uncached times are both around 6 to 8 milliseconds. These measurements do **not** show a significant performance improvement. That is expected for two in-memory products. Caching is still useful as a pattern for later database or computed inventory reads, and it already avoids repeating the catalog lookup.

## Cache invalidation for future updates

If create, update, or delete endpoints are added later:

1. Keep reading through `ProductCacheService`.
2. After a successful inventory write, call `ProductCacheService.Invalidate()`.
3. Let the next `GET /api/productlist` miss the cache and store the updated list.
4. Keep absolute expiration as a safety net if an invalidation is missed.

ClientApp has its own 60-second cache. After a server-side update, the frontend Refresh button or the client cache expiry would still be needed before the browser shows the new data.

## Duplication cleanup

- `Product` and `Category` now live in `InventoryHub.Shared` and are referenced by both applications.
- CORS origins remain only in `ServerApp/appsettings.json`.
- ClientApp settings remain in `wwwroot/appsettings.json`; the development file no longer repeats the same values.

## Trade-offs

- Memory caching is simple and fast for a single server process.
- Cached data can become stale until expiration or explicit invalidation.
- A process restart clears the cache.
- For this sample dataset, the extra cache lookup and development logging can make HIT requests similar to or slightly slower than the uncached baseline.
- `IMemoryCache` is not shared across multiple server instances. A later distributed cache would be needed for that.
