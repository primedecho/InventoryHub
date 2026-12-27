# InventoryHub submission

## Final project title

InventoryHub: Full-Stack Blazor and Minimal API Integration

## Verified public GitHub repository URL

https://github.com/primedecho/InventoryHub

The repository was checked on 27 December 2026. GitHub reported the repository as public, the default branch as `main`, and the URL `https://github.com/primedecho/InventoryHub` returned HTTP 200.

## Copy-ready reflective summary

InventoryHub is a full-stack inventory dashboard built with a Blazor WebAssembly client and an ASP.NET Core Minimal API. The client calls `GET /api/productlist`, deserializes nested product and category JSON, and displays API-derived names, categories, prices, stock, and totals. AI-assisted development was used to draft integration code, diagnostic checks, nested JSON models, and caching structure. Each suggestion was reviewed against the running applications rather than accepted as finished work.

The main challenges were cross-origin browser calls, a route change from `/api/products` to `/api/productlist`, malformed JSON handling, nested category deserialization, and redundant API calls during Blazor navigation. The implemented fixes were a configured `InventoryApi` client, restricted CORS, centralized routes, shared `Product` and `Category` models, `ProductService` with a 60-second client cache, and `ProductCacheService` with a 30-second server cache. Verification used `curl`, browser checks, cache HIT/MISS headers, and request counting. Frontend caching reduced three product-page visits from three API requests to one. Backend caching worked, but the two-product in-memory catalog did not show a large timing improvement. The project is documented in README.md and REFLECTION.md and is available at https://github.com/primedecho/InventoryHub.

## Grading criteria mapping

The final project was reviewed against these six criteria.

| # | Grading criterion | Status | Source files | Documentation |
| --- | --- | --- | --- | --- |
| 1 | Front-end and back-end integration works | Met | `ClientApp/Program.cs`, `ClientApp/Services/ProductService.cs`, `ClientApp/Components/InventoryDashboard.razor`, `ClientApp/Pages/Home.razor`, `ClientApp/Pages/FetchProducts.razor`, `ServerApp/Program.cs`, `ServerApp/ApiRoutes.cs` | `README.md`, `docs/02-Frontend-Integration.md`, `docs/07-Dashboard.md` |
| 2 | Routing, CORS, and JSON integration issues are diagnosed and resolved | Met | `ServerApp/Program.cs`, `ServerApp/appsettings.json`, `ServerApp/ApiRoutes.cs`, `ClientApp/wwwroot/appsettings.json`, `ClientApp/Services/ProductService.cs` | `docs/03-Integration-Debugging.md`, `docs/07-Final-Testing.md`, `REFLECTION.md` |
| 3 | API returns structured JSON with nested category objects, and the client deserializes them | Met | `InventoryHub.Shared/Models/Product.cs`, `InventoryHub.Shared/Models/Category.cs`, `ServerApp/Services/ProductCatalog.cs`, `ClientApp/Services/ProductService.cs`, `ClientApp/Components/InventoryDashboard.razor` | `docs/04-JSON-Structures.md`, `README.md` |
| 4 | Redundant API calls are reduced with frontend and backend caching | Met | `ClientApp/Services/ProductService.cs`, `ClientApp/wwwroot/appsettings.json`, `ServerApp/Services/ProductCacheService.cs`, `ServerApp/appsettings.json`, `ServerApp/Program.cs` | `docs/05-Frontend-Optimization.md`, `docs/06-Backend-Optimization.md`, `docs/07-Final-Testing.md` |
| 5 | Project documentation explains architecture, setup, API, errors, caching, testing, and limitations | Met | `README.md`, `docs/local-development.md`, `docs/01-Backend-API.md` through `docs/07-Final-Testing.md` | `README.md` |
| 6 | Reflection describes AI-assisted development across the four activities | Met | `REFLECTION.md`, `submission/Submission.md` | `REFLECTION.md` |

## Verification against the six criteria

Verified on 27 December 2026.

### 1. Front-end and back-end integration

- ServerApp returned the product list from `GET /api/productlist`.
- ClientApp loaded the dashboard at `/` and `/fetchproducts`.
- The dashboard showed Laptop / Electronics / 1,200.50 / 25 and Headphones / Accessories / 50.00 / 100.
- Summary values calculated from the API response were 2 products, 125 total stock, and 35,012.50 inventory value.

### 2. Routing, CORS, and JSON issues

- `/api/productlist` returned `200 OK`.
- `/api/products` returned `404 Not Found`.
- Allowed ClientApp origins received `Access-Control-Allow-Origin`.
- `https://example.com` did not receive an allow-origin header.
- A stopped ServerApp produced the unavailable-server message.
- A temporary malformed JSON body produced the unreadable-data message.
- A temporary frontend route of `api/products` produced the 404 message.
- The committed configuration uses `/api/productlist` and valid JSON.

### 3. Structured JSON

- The live response included nested `category` objects with `id` and `name`.
- Shared models deserialize those objects.
- The UI displays category names from the API payload.

### 4. Caching and redundant calls

- Three dashboard visits within the client cache window produced one `/api/productlist` request.
- Refresh inventory forced a new request.
- After 62 seconds, the next visit called the API again.
- Backend responses moved from `X-Cache: MISS` to `HIT`, then back to `MISS` after expiration.
- Failed responses were not stored as successful product data.

### 5. Documentation

- `README.md` includes overview, architecture, technologies, structure, simultaneous run instructions, API documentation, example JSON, error handling, CORS, caching, testing results, and known limitations.
- Activity notes remain in `docs/`.

### 6. Reflection

- `REFLECTION.md` covers the four activities: integration code, debugging, structured JSON, and caching.
- It records challenges, reviewed suggestions, implemented changes, verification, and lessons learned.
- It does not attribute suggestions to a specific AI tool.

## How to run for review

From the repository root, use two terminals:

```powershell
dotnet run --project ServerApp --launch-profile https
dotnet run --project ClientApp --launch-profile https
```

Open https://localhost:7201. The API is available at https://localhost:7200/api/productlist.
