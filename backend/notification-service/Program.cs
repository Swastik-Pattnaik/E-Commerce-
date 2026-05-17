using Ecommerce.Shared.Api;
using Ecommerce.Shared.Events;
using Ecommerce.Shared.Messaging;

var builder = WebApplication.CreateBuilder(args);
builder.AddEcommerceDefaults("notification-service");
builder.Services.AddHostedService<ShipmentRequestedConsumer>();
var app = builder.Build();
app.UseEcommerceDefaults();

app.MapPost("/send", async (NotificationRequest request, IEventPublisher events, CancellationToken cancellationToken) =>
{
    await events.PublishAsync("notifications.requested", new NotificationRequestedEvent(request.CustomerId, request.Channel, request.Template, request.Payload), cancellationToken);
    return Results.Accepted($"/send/{Guid.NewGuid()}", ApiResponse<object>.Ok(new { status = "Queued" }));
}).RequireAuthorization();

app.Run();

public sealed record NotificationRequest(Guid CustomerId, string Channel, string Template, object Payload);

public sealed class ShipmentRequestedConsumer(
    IServiceProvider services,
    IConfiguration configuration,
    ILogger<ShipmentRequestedConsumer> logger)
    : KafkaConsumerWorker<ShipmentRequestedEvent>("shipments.requested", "notification-service", services, configuration, logger)
{
    protected override async Task HandleAsync(ShipmentRequestedEvent message, IServiceProvider scopedServices, CancellationToken cancellationToken)
    {
        var events = scopedServices.GetRequiredService<IEventPublisher>();
        await events.PublishAsync("notifications.requested",
            new NotificationRequestedEvent(
                message.OrderId,
                "email",
                "shipment-created",
                new { message.OrderId, message.Provider, message.DestinationCountry }),
            cancellationToken);
    }
}
