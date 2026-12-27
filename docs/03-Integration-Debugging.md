# Activity 2: Debugging and fixing integration issues

This document records the InventoryHub debugging work for API routing, CORS, and JSON handling. Controlled test fixtures were used only during investigation. The final application serves a valid product list from `/api/productlist`.

## Scenario 1 — Incorrect API route

### Change under test

The backend route was updated from `/api/products` to `/api/productlist`. The frontend was left on the outdated `api/products` path so the mismatch could be observed.

### Symptoms

| Check | Result |
| --- | --- |
| Browser Products page | `The product API returned an error (404). Please try again later.` |
| `GET https://localhost:7200/api/products` | `404 Not Found`, empty body |
| `GET https://localhost:7200/api/productlist` | `200 OK` with the product JSON array |
| Browser `fetch('/api/products')` | Status 404 |
| Browser `fetch('/api/productlist')` | Status 200 and valid JSON |

The page did not crash. The existing failed-response handling showed the 404 status.

### Root cause

ClientApp and ServerApp no longer agreed on the product route. The API was healthy, but the frontend requested a path that no longer existed.

### Fix

- ServerApp maps the product list through the centralized constant `ApiRoutes.ProductList` (`/api/productlist`).
- ClientApp reads `ProductListRoute` from `wwwroot/appsettings.json` and `wwwroot/appsettings.Development.json`.
- `FetchProducts.razor` no longer hard-codes the route.

After the frontend correction, the Products page loaded Laptop and Headphones again.

## Scenario 2 — CORS restrictions

### Why CORS is required

ClientApp and ServerApp run on different origins:

- ClientApp: `https://localhost:7201`
- ServerApp: `https://localhost:7200`

Browsers treat a different port as a different origin. JavaScript on ClientApp cannot read a ServerApp response unless ServerApp returns an `Access-Control-Allow-Origin` header that matches the ClientApp origin. CORS is a browser protection. Tools such as `curl` can still receive the JSON because they are not enforcing the browser same-origin policy.

### Existing policy

ServerApp keeps a restricted development policy. Allowed origins are configured in `ServerApp/appsettings.json` and `ServerApp/appsettings.Development.json`:

- `https://localhost:7201`
- `http://localhost:5201`

The policy does not use `AllowAnyOrigin()`.

### Permitted origin

A request with `Origin: https://localhost:7201` returned:

- Status `200 OK`
- `Access-Control-Allow-Origin: https://localhost:7201`
- Preflight `OPTIONS` status `204 No Content` with `Access-Control-Allow-Methods: GET`

From the ClientApp page, `fetch('https://localhost:7200/api/productlist')` succeeded and returned the product array. Browser JavaScript cannot read the CORS response header unless it is exposed, so a readable response body is the browser-side confirmation that the origin was allowed.

### Controlled rejected-origin test

The allowed origins were temporarily changed to `https://localhost:5999`.

| Check | Result |
| --- | --- |
| `curl` with `Origin: https://localhost:7201` | Still `200 OK` with JSON, but **no** `Access-Control-Allow-Origin` header |
| Browser `fetch` from ClientApp | `TypeError: Failed to fetch` |
| Resource timing | Request to `/api/productlist` with `transferSize: 0` |
| Products page | `The product API is unavailable. Make sure ServerApp is running and try again.` |

The missing allow-origin header is the diagnostic clue. The API responded, but the browser blocked ClientApp from reading the response. Blazor surfaces that failure as `HttpRequestException`, which the page already handles.

A separate request with `Origin: https://example.com` also omitted `Access-Control-Allow-Origin`.

### Restoration

The ClientApp origins were restored. The Products page loaded the inventory again, and the allowed-origin response once more included `Access-Control-Allow-Origin: https://localhost:7201`.

## Scenario 3 — Invalid JSON

### Controlled fixtures

The product endpoint temporarily returned three test payloads:

1. Malformed JSON: `{ not-valid-json`
2. Incompatible JSON object: `{"message":"oops"}`
3. Valid products with PascalCase names: `Id`, `Name`, `Price`, `Stock`

### Symptoms and handling

| Fixture | HTTP result | Browser parse | Products page |
| --- | --- | --- | --- |
| `{ not-valid-json` | `200 OK`, `application/json` | `Expected property name or '}' in JSON at position 2` | `The product API returned data that could not be read.` |
| `{"message":"oops"}` | `200 OK`, parsed as an object rather than an array | Valid JSON, wrong shape | `The product API returned data that could not be read.` |
| PascalCase product array | `200 OK` | Valid JSON | Laptop and Headphones displayed |

The application did not crash. `JsonException` and incompatible payloads are caught and shown as a readable error. Failed HTTP responses, such as the earlier 404, remain separate from JSON errors.

### Property naming

ServerApp continues to emit camelCase JSON by default (`id`, `name`, `price`, `stock`). ClientApp deserializes with `JsonSerializerDefaults.Web` and `PropertyNameCaseInsensitive = true`, so both camelCase and PascalCase product arrays bind to the `Product` model.

### Restoration

The endpoint was restored to `Results.Ok(products)`. The final response was:

```json
[{"id":1,"name":"Laptop","price":1200.50,"stock":25},{"id":2,"name":"Headphones","price":50.00,"stock":100}]
```

## Final verification

Both applications were running with the HTTPS launch profiles after the debugging fixtures were removed.

| Check | Result |
| --- | --- |
| `GET /api/productlist` | `200 OK`, camelCase JSON, CORS header for `https://localhost:7201` |
| `GET /api/products` | `404 Not Found` |
| Rejected origin `https://example.com` | No `Access-Control-Allow-Origin` header |
| Products page | Laptop 1200.50 / 25 and Headphones 50.00 / 100 |

No intentionally broken routes or malformed responses remain in the application.
