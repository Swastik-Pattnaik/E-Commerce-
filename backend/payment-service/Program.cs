using Ecommerce.Shared.Api;
using Ecommerce.Shared.Events;
using Ecommerce.Shared.Messaging;
using Ecommerce.Shared.Persistence;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.AddEcommerceDefaults("payment-service");
builder.Services.AddHostedService<OrderCreatedConsumer>();
var app = builder.Build();
app.UseEcommerceDefaults();

app.MapPost("/authorize", async (PaymentRequest request, EcommerceDbContext db, IEventPublisher events, CancellationToken cancellationToken) =>
{
    if (request.Amount <= 0)
    {
        return Results.BadRequest(ApiResponse<object>.Fail("Payment amount must be positive."));
    }

    var idempotencyKey = string.IsNullOrWhiteSpace(request.IdempotencyKey)
        ? $"{request.OrderId:N}:{request.Amount}:{request.Currency}:{request.Provider}"
        : request.IdempotencyKey.Trim();

    var existing = await db.Payments.AsNoTracking().FirstOrDefaultAsync(payment => payment.IdempotencyKey == idempotencyKey, cancellationToken);
    if (existing is not null)
    {
        return Results.Ok(ApiResponse<PaymentResult>.Ok(ToResult(existing)));
    }

    var payment = new PaymentEntity
    {
        Id = Guid.NewGuid(),
        OrderId = request.OrderId,
        Amount = request.Amount,
        Currency = request.Currency.Trim().ToUpperInvariant(),
        Provider = request.Provider.Trim(),
        ProviderReference = $"PAY-{Guid.NewGuid():N}"[..16],
        Status = "Authorized",
        IdempotencyKey = idempotencyKey
    };

    db.Payments.Add(payment);
    await events.PublishAsync("payments.authorized", new PaymentAuthorizedEvent(request.OrderId, payment.Id, request.Amount, payment.Currency), cancellationToken);
    await db.SaveChangesAsync(cancellationToken);

    return Results.Ok(ApiResponse<PaymentResult>.Ok(ToResult(payment)));
}).RequireAuthorization();

app.Run();

static PaymentResult ToResult(PaymentEntity payment) =>
    new(payment.Id, payment.OrderId, payment.Status, payment.Provider);

public sealed record PaymentRequest(Guid OrderId, decimal Amount, string Currency, string Provider, string PaymentToken, string? IdempotencyKey = null);
public sealed record PaymentResult(Guid PaymentId, Guid OrderId, string Status, string Provider);

public sealed class OrderCreatedConsumer(
    IServiceProvider services,
    IConfiguration configuration,
    ILogger<OrderCreatedConsumer> logger)
    : KafkaConsumerWorker<OrderCreatedEvent>("orders.created", "payment-service", services, configuration, logger)
{
    protected override async Task HandleAsync(OrderCreatedEvent message, IServiceProvider scopedServices, CancellationToken cancellationToken)
    {
        var db = scopedServices.GetRequiredService<EcommerceDbContext>();
        var events = scopedServices.GetRequiredService<IEventPublisher>();
        var idempotencyKey = $"order-created:{message.EventId:N}";

        if (await db.Payments.AnyAsync(payment => payment.IdempotencyKey == idempotencyKey, cancellationToken))
        {
            return;
        }

        var payment = new PaymentEntity
        {
            Id = Guid.NewGuid(),
            OrderId = message.OrderId,
            Amount = message.Total,
            Currency = message.Currency,
            Provider = "DemoPay",
            ProviderReference = $"PAY-{Guid.NewGuid():N}"[..16],
            Status = "Authorized",
            IdempotencyKey = idempotencyKey
        };

        db.Payments.Add(payment);
        await events.PublishAsync("payments.authorized", new PaymentAuthorizedEvent(message.OrderId, payment.Id, payment.Amount, payment.Currency), cancellationToken);
    }
}
