# Backend API

ServerApp exposes the first InventoryHub Minimal API endpoint. Product data is stored in memory. ClientApp reads this endpoint from the Products page.

## Endpoint

| Method | Path | Success | Response |
| --- | --- | --- | --- |
| `GET` | `/api/productlist` | `200 OK` | JSON array of products |

Each product contains:

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer | Product identifier |
| `name` | string | Product name |
| `price` | decimal | Monetary value |
| `stock` | integer | Units currently available |
| `category` | object | Nested category with `id` and `name` |

JSON property names use the ASP.NET Core camelCase default. See [04-JSON-Structures.md](04-JSON-Structures.md).

## Sample data

The in-memory catalog is defined in `ServerApp/Services/ProductCatalog.cs`:

| Id | Name | Price | Stock | Category |
| --- | --- | --- | --- | --- |
| 1 | Laptop | 1200.50 | 25 | 101 Electronics |
| 2 | Headphones | 50.00 | 100 | 102 Accessories |

`Price` uses `decimal` in `InventoryHub.Shared/Models/Product.cs`.

## CORS

Browser requests from ClientApp are allowed through a named CORS policy. The permitted development origins are configured in `ServerApp/appsettings.json`:

- `https://localhost:7201`
- `http://localhost:5201`

Those values match the ClientApp launch profiles. Other origins do not receive an `Access-Control-Allow-Origin` header.

## Implementation notes

- The endpoint is mapped with `MapGet(ApiRoutes.ProductList, ...)`, where `ApiRoutes.ProductList` is `/api/productlist`.
- A successful response uses `Results.Ok(products)`, which returns HTTP 200 and `application/json`.
- Unknown routes return HTTP 404.
- In Development, HTTP requests to port 5200 are served directly. Outside Development, HTTPS redirection remains enabled.
- Successful product responses are cached by `ProductCacheService`. See [06-Backend-Optimization.md](06-Backend-Optimization.md).
- Additional CRUD endpoints are not included in this stage.

## Local testing

Start ServerApp from the repository root:

```powershell
dotnet run --project ServerApp --launch-profile https
```

Then request the product list:

```powershell
curl.exe -k https://localhost:7200/api/productlist
```

## Testing results

ServerApp was started independently with the HTTPS launch profile and tested on 27 December 2026. The original tests used `/api/products`. Activity 2 moved the working endpoint to `/api/productlist`.

| Check | Result |
| --- | --- |
| `GET https://localhost:7200/api/productlist` | `200 OK` |
| `Content-Type` | `application/json; charset=utf-8` |
| Response body | `[{"id":1,"name":"Laptop","price":1200.50,"stock":25,"category":{"id":101,"name":"Electronics"}},{"id":2,"name":"Headphones","price":50.00,"stock":100,"category":{"id":102,"name":"Accessories"}}]` |
| JSON parse | Succeeded; array length 2 |
| Laptop values | Id 1, price 1200.50, stock 25, category 101 Electronics |
| Headphones values | Id 2, price 50.00, stock 100, category 102 Accessories |
| HTTP request with redirect follow | `200 OK` with the same JSON body |
| CORS request from `https://localhost:7201` | `Access-Control-Allow-Origin: https://localhost:7201` |
| CORS request from `http://localhost:5201` | `Access-Control-Allow-Origin: http://localhost:5201` |
| CORS preflight `OPTIONS` from ClientApp HTTPS origin | `204 No Content`; GET allowed |
| CORS request from `https://example.com` | No `Access-Control-Allow-Origin` header |
| `GET /api/unknown` | `404 Not Found` |

The endpoint returned valid JSON and the configured sample products.
