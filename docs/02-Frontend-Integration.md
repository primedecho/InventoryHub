# Frontend integration

ClientApp retrieves product data from ServerApp and displays it on the Products page at `/fetchproducts`. Each product includes a nested category. Product retrieval and caching are handled by `ProductService`; see [05-Frontend-Optimization.md](05-Frontend-Optimization.md).

## Data flow

```text
Browser
  └── ClientApp (/fetchproducts)
        ├── Reads ApiBaseUrl from wwwroot/appsettings.json
        ├── Creates the named InventoryApi HttpClient
        ├── GET https://localhost:7200/api/productlist
        ├── Deserializes JSON into Product[]
        └── Renders name, category, price, and stock
              ▲
              │ CORS allows https://localhost:7201 and http://localhost:5201
              │
        ServerApp
          └── In-memory product list
```

Both applications must be running. ClientApp cannot load inventory if ServerApp is stopped.

## HttpClient and dependency injection

`Program.cs` registers two HTTP clients:

1. The default `HttpClient` still points at the ClientApp host. The template Weather page uses it to read `sample-data/weather.json`.
2. A named client, `InventoryApi`, points at the ServerApp base URL and uses a 10-second timeout.

The API base URL comes from application settings:

```json
{
  "ApiBaseUrl": "https://localhost:7200",
  "ProductListRoute": "api/productlist"
}
```

That value is stored in `ClientApp/wwwroot/appsettings.json` and `ClientApp/wwwroot/appsettings.Development.json`.

`ProductService` asks dependency injection for `IHttpClientFactory`, then creates the `InventoryApi` client. The Products page does not hard-code the server address.

## Asynchronous requests

`OnInitializedAsync` runs when the page is first created. The method is asynchronous, so the UI can show a loading message while the HTTP call is in progress:

```csharp
using var response = await httpClient.GetAsync(productListRoute);
```

`await` yields until ServerApp responds, the request fails, or the timeout expires.

## JSON deserialization

A successful response body is JSON. `ReadFromJsonAsync<Product[]>()` converts that JSON into the ClientApp `Product` model:

```csharp
products = await response.Content.ReadFromJsonAsync<Product[]>();
```

The shared model lives in `InventoryHub.Shared/Models/Product.cs` and matches the API fields:

- `Id`
- `Name`
- `Price` (`decimal`)
- `Stock`
- `Category` (`Id`, `Name`)

ASP.NET Core JSON uses camelCase names such as `name` and `price`. The nested `category` object maps onto `Product.Category`.

## Page states

| State | What the user sees |
| --- | --- |
| Loading | `Loading products...` |
| Success | A table of product names, categories, prices, and stock quantities |
| Empty inventory | `No products are currently available.` |
| Failed HTTP response | An error that includes the status code |
| Timeout | A timeout message asking the user to try again |
| Unavailable server | A message asking the user to make sure ServerApp is running |
| Unreadable JSON | A message that the API data could not be read |

Navigation to the page is available from the **Products** link in the sidebar.

## How to run

From the repository root, start each application in its own terminal:

```powershell
dotnet run --project ServerApp --launch-profile https
dotnet run --project ClientApp --launch-profile https
```

Then open https://localhost:7201/fetchproducts.

## Verification

Both applications were started together with the HTTPS launch profiles on 27 December 2026.

| Check | Result |
| --- | --- |
| Products navigation link | Opened `/fetchproducts` |
| API request | ClientApp called `GET https://localhost:7200/api/productlist` |
| Displayed products | Laptop, price 1200.50, stock 25; Headphones, price 50.00, stock 100. Category display was added in Activity 3. |
| ServerApp stopped | Products page showed the unavailable-server message |
| ServerApp restarted | Product table loaded again |
