# InventoryHub

InventoryHub is a full-stack inventory application. A Blazor WebAssembly client loads product data from an ASP.NET Core Minimal API and displays it on a responsive dashboard. Product names, categories, prices, stock quantities, and calculated totals all come from the live API response.

Public repository: [https://github.com/primedecho/InventoryHub](https://github.com/primedecho/InventoryHub)

## Project overview

InventoryHub was built as a staged full-stack integration project:

1. Create independent ClientApp and ServerApp projects.
2. Expose an in-memory product API.
3. Connect the Blazor client to that API.
4. Diagnose and fix routing, CORS, and JSON issues.
5. Return structured JSON with nested category objects.
6. Reduce redundant API calls with frontend and backend caching.
7. Present the inventory on a professional, responsive dashboard.

The current application is read-only. It lists the sample catalog, calculates inventory statistics, and handles loading, empty, and error states.

## Application architecture

```text
Browser
  └── ClientApp  (Blazor WebAssembly)
        ├── InventoryDashboard at / and /fetchproducts
        ├── ProductService
        │     ├── Named HttpClient "InventoryApi"
        │     ├── JSON deserialization into Product[]
        │     ├── Success and error results
        │     └── 60-second client cache
        └── HTTPS origin calls https://localhost:7200
            HTTP origin calls http://localhost:5200
                    │
                    │  GET /api/productlist
                    │  CORS allows the ClientApp origins
                    ▼
              ServerApp  (ASP.NET Core Minimal API)
                    ├── CORS policy "ClientApp"
                    ├── ProductCacheService (IMemoryCache, 30 seconds)
                    └── ProductCatalog (in-memory sample data)
                              │
                              ▼
                    InventoryHub.Shared
                      Product and Category records
```

ClientApp and ServerApp run as separate processes on different ports. The browser treats those ports as different origins, so ServerApp must return CORS headers before ClientApp can read the API response.

## Technologies used

| Area | Technology |
| --- | --- |
| Frontend | Blazor WebAssembly, Razor components, Bootstrap |
| Backend | ASP.NET Core Minimal APIs |
| Shared models | .NET class library with `Product` and `Category` records |
| HTTP | `IHttpClientFactory`, named `InventoryApi` client |
| JSON | `System.Text.Json`, camelCase property names |
| Frontend cache | In-memory `ProductService` cache, 60 seconds |
| Backend cache | ASP.NET Core `IMemoryCache`, 30 seconds |
| Runtime | .NET 11 |

## Project structure

```text
InventoryHub/
├── ClientApp/                          Blazor WebAssembly application
│   ├── Components/InventoryDashboard.razor
│   ├── Layout/                         Shared navigation and layout
│   ├── Pages/                          Dashboard routes
│   ├── Services/ProductService.cs      API access, errors, and client cache
│   ├── wwwroot/appsettings.json        API URLs, route, and cache duration
│   └── Program.cs                      HttpClient and service registration
├── ServerApp/                          ASP.NET Core Minimal API
│   ├── Services/ProductCatalog.cs      In-memory sample products
│   ├── Services/ProductCacheService.cs Server-side product cache
│   ├── ApiRoutes.cs                    Centralized /api/productlist route
│   ├── appsettings.json                CORS origins and cache duration
│   └── Program.cs                      CORS, cache, and endpoint mapping
├── InventoryHub.Shared/                Shared Product and Category models
├── docs/                               Activity and testing notes
├── submission/Submission.md            Peer-review submission mapping
├── FullStackSolution.slnx
├── README.md
├── REFLECTION.md
└── .gitignore
```

## Prerequisites

- [.NET 11 SDK](https://dotnet.microsoft.com/download)
- A trusted ASP.NET Core HTTPS development certificate for the HTTPS profiles:

```powershell
dotnet dev-certs https --trust
```

## Run ClientApp and ServerApp simultaneously

Start each application in its own terminal from the repository root. Both processes must stay running.

Terminal 1:

```powershell
dotnet run --project ServerApp --launch-profile https
```

Terminal 2:

```powershell
dotnet run --project ClientApp --launch-profile https
```

Then open [https://localhost:7201](https://localhost:7201) or [https://localhost:7201/fetchproducts](https://localhost:7201/fetchproducts).

| Application | HTTP | HTTPS |
| --- | --- | --- |
| ClientApp | http://localhost:5201 | https://localhost:7201 |
| ServerApp | http://localhost:5200 | https://localhost:7200 |

HTTP-only profiles are also available. Use matching profiles when running the applications together:

```powershell
dotnet run --project ServerApp --launch-profile http
dotnet run --project ClientApp --launch-profile http
```

Then open [http://localhost:5201](http://localhost:5201). ClientApp calls `https://localhost:7200` from an HTTPS origin and `http://localhost:5200` from an HTTP origin.

Build the solution with:

```powershell
dotnet build FullStackSolution.slnx
```

More local setup detail is in [docs/local-development.md](docs/local-development.md).

## API endpoint documentation

| Method | Path | Success | Response |
| --- | --- | --- | --- |
| `GET` | `/api/productlist` | `200 OK` | JSON array of products |

Each product contains:

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer | Product identifier |
| `name` | string | Product name |
| `price` | decimal | Unit price |
| `stock` | integer | Units currently available |
| `category` | object | Nested category with `id` and `name` |

Unknown routes, including the earlier `/api/products` path, return `404 Not Found`.

HTTPS:

```powershell
curl.exe -k https://localhost:7200/api/productlist
```

HTTP:

```powershell
curl.exe http://localhost:5200/api/productlist
```

## Example JSON response

The live HTTPS response on 27 December 2026 was:

```json
[
  {
    "id": 1,
    "name": "Laptop",
    "price": 1200.50,
    "stock": 25,
    "category": {
      "id": 101,
      "name": "Electronics"
    }
  },
  {
    "id": 2,
    "name": "Headphones",
    "price": 50.00,
    "stock": 100,
    "category": {
      "id": 102,
      "name": "Accessories"
    }
  }
]
```

From that payload the dashboard calculates:

- Product count: `2`
- Total stock: `25 + 100 = 125`
- Inventory value: `(1200.50 × 25) + (50.00 × 100) = 35012.50`

## Error handling and CORS configuration

`ProductService` maps failures to readable dashboard messages. The application does not crash on these cases.

| Condition | User-facing result |
| --- | --- |
| Request in progress | `Loading inventory...` |
| Empty product array | `No products available` |
| Non-success HTTP status, such as 404 | `The product API returned an error (404). Please try again later.` |
| Timeout | Timeout message asking the user to try again |
| ServerApp stopped or blocked by CORS | `The product API is unavailable. Make sure ServerApp is running and try again.` |
| Malformed or incompatible JSON | `The product API returned data that could not be read.` |
| Missing API route setting | Message that the product API route is missing |

CORS is configured in `ServerApp/Program.cs` and `ServerApp/appsettings.json`. The allowed development origins are:

- `https://localhost:7201`
- `http://localhost:5201`

The policy does not use `AllowAnyOrigin()`. A request from `https://example.com` receives the JSON body for non-browser clients, but no `Access-Control-Allow-Origin` header. Browser requests from that origin cannot read the response.

## Frontend and backend caching strategies

### Frontend

`ClientApp/Services/ProductService.cs` caches successful product arrays for `ProductCacheSeconds`. The default is 60 seconds.

- The first dashboard visit calls the API and stores the successful result.
- Later visits within 60 seconds reuse the cache and skip the HTTP request.
- **Refresh inventory** forces a new request even if the cache is still valid.
- Failed responses are not stored as a successful product list.
- Overlapping requests share one in-flight task.

### Backend

`ServerApp/Services/ProductCacheService.cs` uses `IMemoryCache` with the key `product-list`. The default duration is 30 seconds in `ServerApp/appsettings.json`.

- A cache miss reads `ProductCatalog` and stores the successful array.
- A cache hit returns the stored array.
- Setting `ProductCacheSeconds` to `0` disables backend caching.
- Failed responses and unknown routes are not written to the product cache.
- In Development, responses include `X-Cache: MISS` or `X-Cache: HIT`.

## Actual testing results

Testing was performed on 27 December 2026 with .NET SDK 11.0.101. Full notes are in [docs/07-Final-Testing.md](docs/07-Final-Testing.md).

| Check | Result |
| --- | --- |
| `GET /api/productlist` | `200 OK` with nested camelCase JSON |
| JSON parse | 2 products; categories Electronics and Accessories |
| Dashboard with both apps running | Products 2, total stock 125, inventory value 35,012.50 |
| `/api/products` | `404 Not Found` |
| Allowed CORS origins | Matching `Access-Control-Allow-Origin` header |
| Rejected origin `https://example.com` | No allow-origin header |
| ClientApp with ServerApp stopped | Unavailable-server error and Try again |
| Temporary malformed JSON | Unreadable-data error |
| Temporary frontend route `api/products` | 404 error message |
| Frontend cache | Three dashboard visits produced 1 API request; Refresh produced a second request |
| Frontend cache expiration | After 62 seconds, the next visit called the API again |
| Backend cache | First request `MISS`, immediate repeats `HIT`, request after 32 seconds `MISS` |
| Backend cache disabled | Consecutive requests all returned `MISS` |
| Desktop and 390px mobile layouts | Table on desktop; product cards on mobile |
| HTTPS, HTTP, and mixed local profiles | Dashboard loaded after the HTTP URL and Development redirect fixes |
| Release build | Succeeded with 0 warnings and 0 errors |
| Publish | ServerApp and ClientApp published and served the product dashboard |

Frontend request counts from the earlier optimization pass:

| Version | Product page visits | `/api/productlist` requests |
| --- | --- | --- |
| Before frontend caching | 3 | 3 |
| After frontend caching | 3 | 1 |
| After caching plus Refresh | 3 visits and 1 refresh | 2 |

Backend timings after warm-up stayed around 6 to 11 milliseconds. Caching did not produce a large speedup for two in-memory products.

## Known limitations

- Product data is an in-memory sample catalog. There is no database or write API.
- Frontend and backend caches avoid repeat work, but the current payload is already small and fast.
- `X-Cache` is emitted only in Development.
- HTTPS redirection is skipped in Development so local HTTP clients can call the API. Non-development hosting still redirects HTTP to HTTPS.
- A failed Refresh does not erase a still-valid frontend success cache. Navigating to another dashboard route within 60 seconds can redisplay the last successful products while ServerApp is down.
- `/counter` and `/weather` remain reachable as unused template pages. They are not part of the inventory navigation.
- The published ClientApp is a static site and needs a separate static host.

## Additional documentation

- [docs/01-Backend-API.md](docs/01-Backend-API.md)
- [docs/02-Frontend-Integration.md](docs/02-Frontend-Integration.md)
- [docs/03-Integration-Debugging.md](docs/03-Integration-Debugging.md)
- [docs/04-JSON-Structures.md](docs/04-JSON-Structures.md)
- [docs/05-Frontend-Optimization.md](docs/05-Frontend-Optimization.md)
- [docs/06-Backend-Optimization.md](docs/06-Backend-Optimization.md)
- [docs/07-Dashboard.md](docs/07-Dashboard.md)
- [docs/07-Final-Testing.md](docs/07-Final-Testing.md)
- [REFLECTION.md](REFLECTION.md)
- [submission/Submission.md](submission/Submission.md)
