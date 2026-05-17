namespace Ecommerce.Shared.Events;

public abstract record IntegrationEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public DateTimeOffset OccurredAt { get; init; } = DateTimeOffset.UtcNow;
    public string CorrelationId { get; init; } = Guid.NewGuid().ToString("N");
}

public sealed record OrderCreatedEvent(Guid OrderId, Guid CustomerId, decimal Total, string Currency) : IntegrationEvent;

public sealed record PaymentAuthorizedEvent(Guid OrderId, Guid PaymentId, decimal Amount, string Currency) : IntegrationEvent;

public sealed record ShipmentRequestedEvent(Guid OrderId, string Provider, string DestinationCountry) : IntegrationEvent;

public sealed record NotificationRequestedEvent(Guid CustomerId, string Channel, string Template, object Payload) : IntegrationEvent;

