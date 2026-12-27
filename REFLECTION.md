# Reflection on AI-assisted InventoryHub development

This reflection covers the four integration activities completed while building InventoryHub. It records the challenges that actually appeared, the suggestions that were reviewed, the changes that were implemented, the verification that was performed, and the technical lessons that followed. Suggestions are described as AI-assisted recommendations. They are not attributed to a specific product or vendor.

## Activity 1: Generating and refining frontend and backend integration code

### Challenge

ClientApp and ServerApp had to communicate across different local origins. The Blazor client needed a dedicated HTTP client, a configurable API base URL, asynchronous loading, and a page that could show products without hard-coding the server address. The first backend endpoint also had to return decimal prices and allow the ClientApp origin through CORS.

### Suggestions reviewed

AI-assisted suggestions included creating `GET /api/products`, returning an in-memory Laptop and Headphones catalog, enabling CORS for the ClientApp origins, adding a `FetchProducts` page, registering `HttpClient` through dependency injection, and reading the API base URL from `wwwroot/appsettings.json`. Those suggestions were reviewed against the staged project constraints: no nested categories, caching, or CRUD yet, and no hard-coded product rows in the UI.

### Changes implemented

- ServerApp exposed `GET /api/products` with decimal prices and CORS for `https://localhost:7201` and `http://localhost:5201`.
- ClientApp added `/fetchproducts`, a `Product` model, loading/empty/error states, and navigation to the Products page.
- The API base URL stayed in configuration rather than in the Razor page.
- `IHttpClientFactory` was added after the first integration build failed because `Microsoft.Extensions.Http` was missing.

### Verification performed

ServerApp was started independently and returned HTTP 200 with the sample products. Both applications were then started together. The Products page displayed Laptop at 1200.50 / 25 and Headphones at 50.00 / 100. Stopping ServerApp produced the unavailable-server message instead of a blank page.

### Lessons learned

Integration code is only useful after the two applications agree on URL, origin, and JSON shape. Generated client code still needs a correct package reference, a named API client, and a real run of both processes. A successful `curl` response does not prove that the browser can read the same response.

## Activity 2: Diagnosing and resolving routing, CORS and JSON issues

### Challenge

The backend route changed from `/api/products` to `/api/productlist`. The frontend initially kept calling the old path, so the page showed a 404 even though the API process was healthy. CORS failures looked similar to a stopped server because the browser hid the response body. Malformed JSON was a third failure mode: HTTP 200 with a body the client could not deserialize.

### Suggestions reviewed

AI-assisted debugging suggestions included comparing the requested route with the mapped route, inspecting status codes separately from JSON parse errors, testing allowed and rejected CORS origins, and handling `HttpRequestException`, timeouts, and `JsonException` as different cases. Temporary fixtures were used only during diagnosis and were removed afterwards.

### Changes implemented

- ServerApp mapped the product list through `ApiRoutes.ProductList` (`/api/productlist`).
- ClientApp read `ProductListRoute` from configuration instead of hard-coding the path.
- CORS stayed restricted to the ClientApp origins.
- The client distinguished HTTP errors, timeouts, unavailable servers, and unreadable JSON.

### Verification performed

| Check | Result |
| --- | --- |
| `GET /api/products` | `404 Not Found` |
| `GET /api/productlist` | `200 OK` with the product array |
| Outdated frontend route | Products page showed the 404 error message |
| Allowed origin | CORS header present; browser `fetch` succeeded |
| Temporarily rejected origin | Browser `fetch` failed; page showed the unavailable-server message |
| Malformed JSON `{ not-valid-json` | Page showed `The product API returned data that could not be read.` |
| Restored configuration | Laptop and Headphones displayed again |

The same routing and malformed-JSON checks were repeated during the final quality review on 27 December 2026.

### Lessons learned

A 404, a CORS block, and a JSON parse error can all look like "the page did not load." The useful diagnostic sequence is route, status code, CORS headers, then response body. Browser tools and `curl` answer different questions: `curl` can read a response that the browser is forbidden to expose.

## Activity 3: Designing and implementing structured JSON responses

### Challenge

The product payload needed a nested category object rather than a flat category string. The API, the shared models, and the Blazor page all had to agree on that shape. camelCase JSON also had to deserialize onto PascalCase C# properties, including the nested `category.id` and `category.name` fields.

### Suggestions reviewed

AI-assisted suggestions included adding a `Category` record, nesting it on `Product`, returning category 101 Electronics for Laptop and 102 Accessories for Headphones, and displaying `product.Category?.Name` in the client. The nested object was kept as a real JSON object, not a stringified value.

### Changes implemented

- `InventoryHub.Shared` now owns `Product` and `Category`.
- `/api/productlist` returns nested category objects.
- The dashboard displays category names from the deserialized objects.
- `ProductService` deserializes with `JsonSerializerDefaults.Web` and case-insensitive property matching.

### Verification performed

The live response contained:

```json
[{"id":1,"name":"Laptop","price":1200.50,"stock":25,"category":{"id":101,"name":"Electronics"}},{"id":2,"name":"Headphones","price":50.00,"stock":100,"category":{"id":102,"name":"Accessories"}}]
```

JSON parsing succeeded. Browser inspection showed numeric `id`, `price`, `stock`, and `category.id` values. The UI rendered Electronics and Accessories. The later dashboard continued to display those category names from the API rather than from hard-coded labels.

### Lessons learned

A nested JSON contract has to be updated on both sides of the HTTP boundary. Shared models reduce drift. Display code should read the nested object after deserialization instead of assuming a flat string. Verifying the raw response and the rendered category names catches mismatches that a successful HTTP 200 alone would miss.

## Activity 4: Reducing redundant API calls and implementing caching strategies

### Challenge

Blazor creates a new page instance on each navigation to the product route, so every visit repeated the same HTTP request and deserialization. The backend also rebuilt the same successful product response on every call. Failed responses had to stay out of both caches. The sample catalog was already tiny, so any claimed speedup needed measurement rather than assumption.

### Suggestions reviewed

AI-assisted suggestions included a scoped `ProductService`, a timed client cache, a Refresh action that bypasses the cache, `IMemoryCache` on the server, configurable cache durations, HIT/MISS diagnostics in Development, and no caching of failed responses. Shared models and de-duplicated settings were also reviewed as cleanup after the cache work.

### Changes implemented

- `ProductService` owns retrieval, deserialization, error mapping, in-flight request sharing, and a 60-second success cache.
- Refresh inventory forces a new request.
- `ProductCacheService` caches successful server responses for 30 seconds by default.
- `ProductCacheSeconds` of `0` disables the corresponding cache.
- Development responses include `X-Cache`.
- Duplicate `Product`/`Category` models and repeated configuration values were removed.

### Verification performed

Frontend measurements:

| Version | Product page visits | `/api/productlist` requests |
| --- | --- | --- |
| Before optimization | 3 | 3 |
| After optimization | 3 | 1 |
| After optimization + Refresh | 3 visits and 1 refresh | 2 |

Later dashboard measurements confirmed the same pattern: three visits produced one request, Refresh produced another, and a visit after 62 seconds called the API again.

Backend measurements:

- First request after startup: `X-Cache: MISS`
- Immediate repeats: `X-Cache: HIT`
- Request after 32 seconds: `X-Cache: MISS`
- `ProductCacheSeconds=0`: consecutive requests all `MISS`

After warm-up, cached and uncached backend times were both around 6 to 11 milliseconds. The measurements did not show a meaningful speedup for two in-memory products. That result was documented instead of being replaced with an assumed improvement.

### Lessons learned

Caching is a correctness problem as well as a performance problem. Failed responses must not be stored as successful inventory. Client and server caches expire independently, so a Refresh button is still needed. Measure the actual request counts and timings. For this catalog, the useful result was fewer redundant browser requests, not a dramatic backend speedup.

## Overall reflection

AI-assisted development was useful for generating a first integration path, proposing diagnostic checks, and suggesting cache structure. The generated or suggested code still had to be compiled, run, and compared with live HTTP results. Several real defects appeared only during execution: a missing HTTP factory package, a route mismatch, CORS behavior that `curl` could not reveal, HTTP profile mismatches, and cache timings that did not match an expected performance win.

The durable practice from these four activities is to treat AI output as a draft, keep the client and server contracts explicit, and verify each change with the actual API response and the running UI.
