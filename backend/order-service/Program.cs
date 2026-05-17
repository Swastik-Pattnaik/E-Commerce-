using Ecommerce.Shared.Api;
using Ecommerce.Shared.Events;
using Ecommerce.Shared.Messaging;
using Ecommerce.Shared.Persistence;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.AddEcommerceDefaults("order-service");
builder.Services.AddSignalR();

var app = builder.Build();
app.UseEcommerceDefaults();
app.MapHub<OrderHub>("/hubs/orders");

app.MapGet("/orders/{id:guid}", async (Guid id, EcommerceDbContext db, CancellationToken cancellationToken) =>
    await ProjectOrder(db.Orders.AsNoTracking().Where(order => order.Id == id)).FirstOrDefaultAsync(cancellationToken) is { } order
        ? Results.Ok(ApiResponse<OrderDto>.Ok(order))
        : Results.NotFound(ApiResponse<object>.Fail("Order not found.")))
    .RequireAuthorization();

app.MapPost("/orders", async (CreateOrderRequest request, EcommerceDbContext db, IEventPublisher events, IHubContext<OrderHub> hub, CancellationToken cancellationToken) =>
{
    if (request.Items.Count == 0)
    {
        return Results.BadRequest(ApiResponse<object>.Fail("Order must contain at least one item."));
    }

    var idempotencyKey = string.IsNullOrWhiteSpace(request.IdempotencyKey)
        ? $"{request.CustomerId:N}:{string.Join(",", request.Items.Select(item => $"{item.ProductId:N}:{item.Quantity}:{item.UnitPrice}"))}"
        : request.IdempotencyKey.Trim();

    var existing = await ProjectOrder(db.Orders.AsNoTracking().Where(order => order.IdempotencyKey == idempotencyKey)).FirstOrDefaultAsync(cancellationToken);
    if (existing is not null)
    {
        return Results.Ok(ApiResponse<OrderDto>.Ok(existing));
    }

    var productIds = request.Items.Select(item => item.ProductId).ToArray();
    var products = await db.Products.Where(product => productIds.Contains(product.Id)).ToDictionaryAsync(product => product.Id, cancellationToken);
    foreach (var item in request.Items)
    {
        if (!products.TryGetValue(item.ProductId, out var product))
        {
            return Results.BadRequest(ApiResponse<object>.Fail($"Product {item.ProductId} does not exist."));
        }

        if (product.Stock < item.Quantity)
        {
            return Results.Conflict(ApiResponse<object>.Fail($"Insufficient stock for {product.Name}."));
        }

        product.Stock -= item.Quantity;
    }

    var order = new OrderEntity
    {
        Id = Guid.NewGuid(),
        CustomerId = request.CustomerId,
        Currency = request.Currency.Trim().ToUpperInvariant(),
        Status = "Created",
        IdempotencyKey = idempotencyKey,
        Items = request.Items.Select(item => new OrderItemEntity
        {
            ProductId = item.ProductId,
            Quantity = item.Quantity,
            UnitPrice = item.UnitPrice
        }).ToList()
    };
    order.Total = order.Items.Sum(item => item.Quantity * item.UnitPrice);

    db.Orders.Add(order);
    await events.PublishAsync("orders.created", new OrderCreatedEvent(order.Id, request.CustomerId, order.Total, order.Currency), cancellationToken);
    await db.SaveChangesAsync(cancellationToken);

    var dto = ToDto(order);
    await hub.Clients.Group(order.Id.ToString()).SendAsync("orderUpdated", dto, cancellationToken);
    return Results.Created($"/orders/{order.Id}", ApiResponse<OrderDto>.Ok(dto));
}).RequireAuthorization();

app.MapPost("/orders/{id:guid}/status", async (Guid id, UpdateOrderStatusRequest request, EcommerceDbContext db, IHubContext<OrderHub> hub, CancellationToken cancellationToken) =>
{
    var order = await db.Orders.Include(existing => existing.Items).FirstOrDefaultAsync(existing => existing.Id == id, cancellationToken);
    if (order is null)
    {
        return Results.NotFound(ApiResponse<object>.Fail("Order not found."));
    }

    order.Status = request.Status.Trim();
    order.UpdatedAt = DateTimeOffset.UtcNow;
    order.Version++;
    await db.SaveChangesAsync(cancellationToken);

    var dto = ToDto(order);
    await hub.Clients.Group(id.ToString()).SendAsync("orderUpdated", dto, cancellationToken);
    return Results.Ok(ApiResponse<OrderDto>.Ok(dto));
}).RequireAuthorization();

app.Run();

static IQueryable<OrderDto> ProjectOrder(IQueryable<OrderEntity> query) =>
    query.Select(order => new OrderDto(
        order.Id,
        order.CustomerId,
        order.Currency,
        order.Total,
        order.Status,
        order.Items.Select(item => new OrderItemDto(item.ProductId, item.Quantity, item.UnitPrice)).ToList(),
        order.CreatedAt));

static OrderDto ToDto(OrderEntity order) =>
    new(order.Id, order.CustomerId, order.Currency, order.Total, order.Status,
        order.Items.Select(item => new OrderItemDto(item.ProductId, item.Quantity, item.UnitPrice)).ToList(),
        order.CreatedAt);

public sealed class OrderHub : Hub
{
    public Task TrackOrder(string orderId) => Groups.AddToGroupAsync(Context.ConnectionId, orderId);
}

public sealed record CreateOrderRequest(Guid CustomerId, string Currency, List<OrderItemDto> Items, string? IdempotencyKey = null);
public sealed record UpdateOrderStatusRequest(string Status);
public sealed record OrderDto(Guid Id, Guid CustomerId, string Currency, decimal Total, string Status, List<OrderItemDto> Items, DateTimeOffset CreatedAt);
public sealed record OrderItemDto(Guid ProductId, int Quantity, decimal UnitPrice);
