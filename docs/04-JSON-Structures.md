# JSON structures

Activity 3 extends `/api/productlist` so each product includes a nested category object. The API and the Blazor client both use strongly typed models for that shape.

## Actual API response

`GET https://localhost:7200/api/productlist` returned HTTP 200 and `Content-Type: application/json; charset=utf-8` on 27 December 2026:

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

The live compact response was:

```json
[{"id":1,"name":"Laptop","price":1200.50,"stock":25,"category":{"id":101,"name":"Electronics"}},{"id":2,"name":"Headphones","price":50.00,"stock":100,"category":{"id":102,"name":"Accessories"}}]
```

## Nested objects

A nested object is a JSON object stored as the value of another property. Here, `category` is not a string such as `"Electronics"`. It is an object with its own `id` and `name` fields.

That structure lets the client read both the category identifier and the category name without a second request.

## DTOs and models

A DTO, or data transfer object, describes the data that crosses the HTTP boundary. InventoryHub uses matching models on each side:

| Project | Type | Role |
| --- | --- | --- |
| ServerApp | `ServerApp.Models.Product` | API response model |
| ServerApp | `ServerApp.Models.Category` | Nested category model |
| ClientApp | `ClientApp.Models.Product` | Deserialization target |
| ClientApp | `ClientApp.Models.Category` | Nested category target |

ServerApp uses records because the in-memory catalog is created once and returned as-is. ClientApp uses classes with settable properties so `System.Text.Json` can populate them during deserialization.

## Serialization

Serialization converts C# objects into JSON. ASP.NET Core does this when the Minimal API returns `Results.Ok(products)`.

The default serializer writes camelCase property names:

- `Id` becomes `id`
- `Category` becomes `category`
- `Name` on the nested object becomes `category.name`

Numeric values stay JSON numbers. `price` is a decimal in C# and appears as `1200.50` or `50.00`. `id`, `stock`, and `category.id` appear as integers.

## Deserialization

Deserialization converts JSON back into C# objects. `FetchProducts.razor` calls:

```csharp
products = await response.Content.ReadFromJsonAsync<Product[]>(JsonOptions);
```

`JsonSerializerDefaults.Web` maps camelCase JSON onto the PascalCase C# properties. The nested `category` object is deserialized into `Product.Category`.

The Products page then displays `product.Category?.Name`, which rendered **Electronics** for Laptop and **Accessories** for Headphones.

## Verification

Postman was not installed on the development machine. The response was tested with `curl` and browser developer tools from the ClientApp origin.

| Check | Result |
| --- | --- |
| Status | `200 OK` |
| JSON parse | Succeeded; array length 2 |
| Laptop category | `id` 101, `name` Electronics |
| Headphones category | `id` 102, `name` Accessories |
| Browser types | `id`, `price`, `stock`, and `category.id` were numbers |
| Frontend table | Name, Category, Price, and Stock displayed for both products |
