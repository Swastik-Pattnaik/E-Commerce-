using Ecommerce.Shared.Api;
using Ecommerce.Shared.Persistence;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.AddEcommerceDefaults("product-service");
var app = builder.Build();
app.UseEcommerceDefaults();

app.MapGet("/catalog", async (EcommerceDbContext db, CancellationToken cancellationToken) =>
{
    var products = await db.Products
        .AsNoTracking()
        .OrderBy(product => product.Category)
        .ThenBy(product => product.Name)
        .Select(product => new ProductDto(product.Id, product.Name, product.Category, product.Price, product.Currency, product.Stock))
        .ToListAsync(cancellationToken);

    return ApiResponse<IEnumerable<ProductDto>>.Ok(products);
}).RequireRateLimiting("standard");

app.MapGet("/catalog/{id:guid}", async (Guid id, EcommerceDbContext db, CancellationToken cancellationToken) =>
    await db.Products.AsNoTracking().FirstOrDefaultAsync(product => product.Id == id, cancellationToken) is { } product
        ? Results.Ok(ApiResponse<ProductDto>.Ok(new ProductDto(product.Id, product.Name, product.Category, product.Price, product.Currency, product.Stock)))
        : Results.NotFound(ApiResponse<object>.Fail("Product not found.")));

app.MapPost("/catalog", async (CreateProductRequest request, EcommerceDbContext db, CancellationToken cancellationToken) =>
{
    if (request.Price <= 0 || request.Stock < 0)
    {
        return Results.BadRequest(ApiResponse<object>.Fail("Price must be positive and stock cannot be negative."));
    }

    var product = new ProductEntity
    {
        Id = Guid.NewGuid(),
        Sku = string.IsNullOrWhiteSpace(request.Sku) ? $"SKU-{Guid.NewGuid():N}"[..16] : request.Sku.Trim(),
        Name = request.Name.Trim(),
        Category = request.Category.Trim(),
        Price = request.Price,
        Currency = request.Currency.Trim().ToUpperInvariant(),
        Stock = request.Stock
    };

    db.Products.Add(product);
    await db.SaveChangesAsync(cancellationToken);

    return Results.Created($"/catalog/{product.Id}", ApiResponse<ProductDto>.Ok(new ProductDto(product.Id, product.Name, product.Category, product.Price, product.Currency, product.Stock)));
}).RequireAuthorization("Admin");

app.Run();

public sealed record ProductDto(Guid Id, string Name, string Category, decimal Price, string Currency, int Stock);
public sealed record CreateProductRequest(string Name, string Category, decimal Price, string Currency, int Stock, string? Sku = null);
