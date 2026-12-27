using ServerApp;
using ServerApp.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();

var clientAppOrigins = builder.Configuration
    .GetSection("Cors:ClientAppOrigins")
    .Get<string[]>() ?? [];

builder.Services.AddCors(options =>
{
    options.AddPolicy("ClientApp", policy =>
    {
        if (clientAppOrigins.Length == 0)
        {
            return;
        }

        policy.WithOrigins(clientAppOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseCors("ClientApp");

Product[] products =
[
    new(1, "Laptop", 1200.50m, 25, new Category(101, "Electronics")),
    new(2, "Headphones", 50.00m, 100, new Category(102, "Accessories"))
];

app.MapGet(ApiRoutes.ProductList, () => Results.Ok(products))
    .WithName("GetProducts")
    .Produces<Product[]>(StatusCodes.Status200OK);

app.Run();
