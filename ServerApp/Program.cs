using InventoryHub.Shared.Models;
using ServerApp;
using ServerApp.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddMemoryCache();
builder.Services.AddSingleton<ProductCatalog>();
builder.Services.AddSingleton<ProductCacheService>();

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

if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

app.UseCors("ClientApp");

app.MapGet(ApiRoutes.ProductList, (ProductCacheService productCache, HttpContext httpContext, IHostEnvironment environment) =>
{
    try
    {
        var products = productCache.GetProducts(out var cacheHit);

        if (environment.IsDevelopment())
        {
            httpContext.Response.Headers["X-Cache"] = cacheHit ? "HIT" : "MISS";
        }

        return Results.Ok(products);
    }
    catch (Exception)
    {
        return Results.Problem("The product list could not be generated.");
    }
})
.WithName("GetProducts")
.Produces<Product[]>(StatusCodes.Status200OK);

app.Run();
