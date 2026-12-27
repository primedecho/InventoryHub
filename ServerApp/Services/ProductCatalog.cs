using InventoryHub.Shared.Models;

namespace ServerApp.Services;

public sealed class ProductCatalog
{
    private static readonly Product[] Products =
    [
        new(1, "Laptop", 1200.50m, 25, new Category(101, "Electronics")),
        new(2, "Headphones", 50.00m, 100, new Category(102, "Accessories"))
    ];

    public Product[] GetProducts() => Products;
}
