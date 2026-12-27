# Final testing and production readiness

This document records the InventoryHub quality-assurance review on 27 December 2026. Both applications were tested independently and together. Temporary fixtures used during malformed JSON and incorrect-route checks were removed before the final commit.

## Environment

| Item | Value |
| --- | --- |
| SDK | .NET 11.0.101 |
| Target framework | `net11.0` |
| ClientApp HTTPS | `https://localhost:7201` |
| ClientApp HTTP | `http://localhost:5201` |
| ServerApp HTTPS | `https://localhost:7200` |
| ServerApp HTTP | `http://localhost:5200` |
| Product route | `GET /api/productlist` |

## Problems found and fixed

Two runnability issues blocked a developer who followed the HTTP instructions.

1. ClientApp always called `https://localhost:7200`. Starting both applications with `--launch-profile http` left ServerApp listening only on port 5200, so the dashboard showed the unavailable-server error even though `http://localhost:5200/api/productlist` returned the product list.
2. After ClientApp started choosing the HTTP API from an HTTP origin, mixed or published hosting failed when ServerApp redirected `http://localhost:5200` to HTTPS. The redirect response did not include CORS headers, and the browser reported the API as unavailable.

Fixes:

- ClientApp now reads `ApiBaseUrl` for HTTPS origins and `ApiBaseUrlHttp` for HTTP origins.
- In Development, ServerApp no longer redirects HTTP API requests to HTTPS. HTTPS redirection remains enabled outside Development.

After those changes, matching HTTP profiles, matching HTTPS profiles, HTTP ClientApp with HTTPS ServerApp, and the published outputs all loaded the dashboard.

## Independent ServerApp results

ServerApp was started alone with `--launch-profile https`.

| Check | Result |
| --- | --- |
| `GET https://localhost:7200/api/productlist` | `200 OK`, `application/json; charset=utf-8` |
| Response body | `[{"id":1,"name":"Laptop","price":1200.50,"stock":25,"category":{"id":101,"name":"Electronics"}},{"id":2,"name":"Headphones","price":50.00,"stock":100,"category":{"id":102,"name":"Accessories"}}]` |
| JSON parse | 2 products; nested categories 101 Electronics and 102 Accessories |
| Calculated totals from the response | Count 2, total stock 125, inventory value 35012.50 |
| `GET /api/products` | `404 Not Found` |
| `GET /api/unknown` | `404 Not Found` |
| HTTP `GET http://localhost:5200/api/productlist` with redirect follow | `200 OK` with the same JSON |
| CORS `Origin: https://localhost:7201` | `Access-Control-Allow-Origin: https://localhost:7201` |
| CORS `Origin: http://localhost:5201` | `Access-Control-Allow-Origin: http://localhost:5201` |
| CORS `Origin: https://example.com` | No `Access-Control-Allow-Origin` header |
| Preflight `OPTIONS` from the HTTPS ClientApp origin | `204 No Content`; `Access-Control-Allow-Methods: GET` |
| First request after startup | `X-Cache: MISS` |
| Immediate repeat | `X-Cache: HIT` |
| Request after 32 seconds | `X-Cache: MISS` |
| Repeat after expiration | `X-Cache: HIT` |
| `ProductCacheSeconds=0` | Three consecutive requests all returned `X-Cache: MISS` |
| 404 followed by product list | Product cache remained `HIT`; the failed route was not stored as product data |

ServerApp was also started alone with `--launch-profile http`. `GET http://localhost:5200/api/productlist` returned `200 OK` and the same nested JSON. HTTPS port 7200 was not listening.

## Independent ClientApp results

ClientApp was started alone with `--launch-profile https` while ServerApp was stopped.

| Check | Result |
| --- | --- |
| Application shell | Loaded at `https://localhost:7201/` |
| Dashboard | `Unable to load inventory` / `The product API is unavailable. Make sure ServerApp is running and try again.` |
| Try again after ServerApp started | Dashboard loaded Laptop and Headphones |

## Combined application results

Both applications were run together after the fixes.

| Check | Result |
| --- | --- |
| HTTPS profiles | Dashboard requested `https://localhost:7200/api/productlist` and rendered the inventory |
| HTTP profiles | Dashboard requested `http://localhost:5200/api/productlist` and rendered the inventory |
| HTTP ClientApp with HTTPS ServerApp | Dashboard requested `http://localhost:5200/api/productlist` and rendered the inventory |
| `/` and `/fetchproducts` | Both showed the same API-derived products and totals |
| Desktop layout | Product table visible; cards hidden |
| Mobile layout at 390px | Table hidden; product cards shown for Laptop and Headphones |
| Summary cards | Products 2, total stock 125, inventory value 35,012.50 |
| Row values | Laptop 1,200.50 × 25 = 30,012.50; Headphones 50.00 × 100 = 5,000.00 |
| Refresh inventory | Forced a new `/api/productlist` request and redisplayed the same totals |
| Loading | Refresh showed `Loading inventory...` |
| Browser `fetch('/api/productlist')` from ClientApp | Status 200 and the nested product JSON |
| Browser `fetch('/api/products')` | Status 404 |
| Temporary frontend route `api/products` | Dashboard showed `The product API returned an error (404). Please try again later.` |
| Temporary malformed body `{ not-valid-json` | Dashboard showed `The product API returned data that could not be read.` |
| ServerApp stopped, then Refresh | Unavailable-server error; the failure was not rendered as product data |
| Navigate after a failed refresh, within 60 seconds | Last successful frontend cache was reused and the previous products reappeared |

The committed ClientApp route is `api/productlist`. The committed ServerApp endpoint returns the valid product array.

## Frontend cache measurements

Request counts were taken from browser resource timing for `/api/productlist`.

| Step | `/api/productlist` requests |
| --- | --- |
| Open `/` | 1 |
| Navigate to `/fetchproducts` | 1 |
| Navigate back to `/` | 1 |
| Refresh inventory | 2 |
| Wait 62 seconds, then open `/fetchproducts` | One additional request after the 60-second client cache expired |

The first successful HTTPS dashboard request in the clean measurement completed in 3.4 ms. A later HTTPS dashboard request completed in 16.5 ms.

## Backend timing measurements

Times are `curl` `time_total` values in seconds against `https://localhost:7200/api/productlist`.

Independent HTTPS ServerApp, first process:

| Request | `X-Cache` | Time |
| --- | --- | --- |
| 1 | `MISS` | 0.071420 |
| 2 | `HIT` | 0.009323 |
| Later HIT sample | `HIT` | 0.006042 to 0.008604 |

Later HTTPS ServerApp process, after warm-up:

| Request | `X-Cache` | Time |
| --- | --- | --- |
| 1 | `MISS` | 0.011801 |
| 2 | `HIT` | 0.011095 |
| 3 | `HIT` | 0.011325 |
| 4 | `HIT` | 0.010583 |
| 5 | `HIT` | 0.011461 |
| 6 | `HIT` | 0.010620 |

The first independent request was slower because of process and HTTPS warm-up. After warm-up, cached request times stayed around 6 to 11 milliseconds. These measurements do not show a large speedup for two in-memory products.

## Release build and publish

```powershell
dotnet build FullStackSolution.slnx -c Release
dotnet publish ServerApp/ServerApp.csproj -c Release -o artifacts/publish/ServerApp
dotnet publish ClientApp/ClientApp.csproj -c Release -o artifacts/publish/ClientApp
```

| Check | Result |
| --- | --- |
| Release build | Succeeded with 0 warnings and 0 errors |
| ServerApp publish | Produced `ServerApp.dll` and configuration files |
| ClientApp publish | Produced static `wwwroot` assets, including `_framework` and `appsettings.json` |
| Published ServerApp | Started and returned the product list on HTTPS and HTTP |
| Published ClientApp | Served from `http://localhost:5201` and loaded the dashboard from the published API |

`artifacts/` is ignored by git. The ClientApp publish completed without the optional `wasm-tools` workload, so assemblies were not fully optimized for size.

## Configuration and repository hygiene

Tracked files were scanned for secrets, tokens, and absolute local paths. None were found. Development URLs use `localhost` only.

A new developer can run the applications from the repository root with the commands in `README.md` and `docs/local-development.md`:

```powershell
dotnet run --project ServerApp --launch-profile https
dotnet run --project ClientApp --launch-profile https
```

HTTP profiles work when both applications use `--launch-profile http`.

## Known limitations

- Product data is still an in-memory sample catalog. There is no database or write API.
- Frontend and backend caches help avoid repeat work, but the current two-product payload is already fast.
- `X-Cache` is emitted only in Development.
- HTTPS redirection is skipped in Development so local HTTP clients can call the API. Non-development hosting still redirects HTTP to HTTPS.
- A failed Refresh does not erase a still-valid frontend success cache. Navigating to another dashboard route within 60 seconds can redisplay the last successful products while ServerApp is down.
- `/counter` and `/weather` remain reachable as unused template pages. They are not part of the inventory navigation.
- The published ClientApp is a static site and needs a separate static host. The local publish check used a simple HTTP file server on the already allowed origin `http://localhost:5201`.
