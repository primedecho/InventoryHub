# Inventory dashboard

ClientApp now presents inventory as a responsive dashboard. Product names, categories, prices, stock quantities, and calculated totals all come from `GET /api/productlist`. `ProductService` still owns HTTP access, JSON deserialization, error mapping, and the 60-second client cache.

## What the dashboard shows

- Summary cards for product count, total stock, and inventory value
- A product table on desktop
- Product cards on smaller screens
- Refresh inventory
- Loading, empty, and error states

Inventory value is `sum(price * stock)` for the products returned by the API. Nothing in the dashboard hard-codes Laptop, Headphones, or the summary figures.

`/` and `/fetchproducts` both render `InventoryDashboard`. Navigation lists **Dashboard** and **Inventory**.

## How to run

From the repository root, start each application in its own terminal:

```powershell
dotnet run --project ServerApp --launch-profile https
dotnet run --project ClientApp --launch-profile https
```

Then open https://localhost:7201 or https://localhost:7201/fetchproducts.

## Verification

Both applications were started together with the HTTPS launch profiles on 27 December 2026. The live API response was:

```json
[{"id":1,"name":"Laptop","price":1200.50,"stock":25,"category":{"id":101,"name":"Electronics"}},{"id":2,"name":"Headphones","price":50.00,"stock":100,"category":{"id":102,"name":"Accessories"}}]
```

| Check | Result |
| --- | --- |
| Desktop dashboard | Table showed Laptop / Electronics / 1,200.50 / 25 and Headphones / Accessories / 50.00 / 100 |
| Summary from API data | Products 2, total stock 125, inventory value 35,012.50 |
| Navigation | Dashboard opened `/`; Inventory opened `/fetchproducts` |
| Refresh inventory | Dashboard reloaded the same API-derived figures |
| Loading | Refresh showed `Loading inventory...` |
| Mobile layout at 390px | Summary stacked, product cards replaced the table |
| Empty API response `[]` | Dashboard showed `No products available` |
| ServerApp stopped | Dashboard showed the unavailable-server message and Try again |
| ServerApp restarted | Try again restored the product table and summary |
