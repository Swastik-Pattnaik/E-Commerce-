using Ecommerce.Shared.Api;
using Ecommerce.Shared.Events;
using Ecommerce.Shared.Messaging;
using Ecommerce.Shared.Persistence;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.AddEcommerceDefaults("shipping-service");
builder.Services.AddHostedService<PaymentAuthorizedConsumer>();
var app = builder.Build();
app.UseEcommerceDefaults();

app.MapPost("/shipments", async (ShipmentRequest request, EcommerceDbContext db, IEventPublisher events, CancellationToken cancellationToken) =>
{
    var idempotencyKey = string.IsNullOrWhiteSpace(request.IdempotencyKey)
        ? $"{request.OrderId:N}:{request.Provider}:{request.DestinationCountry}:{request.PostalCode}"
        : request.IdempotencyKey.Trim();

    var existing = await db.Shipments.AsNoTracking().FirstOrDefaultAsync(shipment => shipment.IdempotencyKey == idempotencyKey, cancellationToken);
    if (existing is not null)
    {
        return Results.Ok(ApiResponse<ShipmentDto>.Ok(ToDto(existing)));
    }

    var shipment = new ShipmentEntity
    {
        Id = Guid.NewGuid(),
        OrderId = request.OrderId,
        Provider = request.Provider.Trim(),
        Status = "LabelCreated",
        TrackingNumber = $"TRK-{Random.Shared.Next(100000, 999999)}",
        DestinationCountry = request.DestinationCountry.Trim().ToUpperInvariant(),
        IdempotencyKey = idempotencyKey
    };

    db.Shipments.Add(shipment);
    await events.PublishAsync("shipments.requested", new ShipmentRequestedEvent(request.OrderId, shipment.Provider, shipment.DestinationCountry), cancellationToken);
    await db.SaveChangesAsync(cancellationToken);

    return Results.Created($"/shipments/{shipment.Id}", ApiResponse<ShipmentDto>.Ok(ToDto(shipment)));
}).RequireAuthorization();

app.Run();

static ShipmentDto ToDto(ShipmentEntity shipment) =>
    new(shipment.Id, shipment.OrderId, shipment.Provider, shipment.Status, shipment.TrackingNumber ?? "");

public sealed record ShipmentRequest(Guid OrderId, string Provider, string DestinationCountry, string PostalCode, string? IdempotencyKey = null);
public sealed record ShipmentDto(Guid ShipmentId, Guid OrderId, string Provider, string Status, string TrackingNumber);

public sealed class PaymentAuthorizedConsumer(
    IServiceProvider services,
    IConfiguration configuration,
    ILogger<PaymentAuthorizedConsumer> logger)
    : KafkaConsumerWorker<PaymentAuthorizedEvent>("payments.authorized", "shipping-service", services, configuration, logger)
{
    protected override async Task HandleAsync(PaymentAuthorizedEvent message, IServiceProvider scopedServices, CancellationToken cancellationToken)
    {
        var db = scopedServices.GetRequiredService<EcommerceDbContext>();
        var events = scopedServices.GetRequiredService<IEventPublisher>();
        var idempotencyKey = $"payment-authorized:{message.EventId:N}";

        if (await db.Shipments.AnyAsync(shipment => shipment.IdempotencyKey == idempotencyKey, cancellationToken))
        {
            return;
        }

        var shipment = new ShipmentEntity
        {
            Id = Guid.NewGuid(),
            OrderId = message.OrderId,
            Provider = "DemoShip",
            Status = "LabelCreated",
            TrackingNumber = $"TRK-{Random.Shared.Next(100000, 999999)}",
            DestinationCountry = "US",
            IdempotencyKey = idempotencyKey
        };

        db.Shipments.Add(shipment);
        await events.PublishAsync("shipments.requested", new ShipmentRequestedEvent(message.OrderId, shipment.Provider, shipment.DestinationCountry), cancellationToken);
    }
}
