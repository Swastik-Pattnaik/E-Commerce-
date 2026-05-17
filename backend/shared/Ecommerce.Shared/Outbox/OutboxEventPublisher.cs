using System.Text.Json;
using Ecommerce.Shared.Events;
using Ecommerce.Shared.Messaging;
using Ecommerce.Shared.Persistence;

namespace Ecommerce.Shared.Outbox;

public sealed class OutboxEventPublisher(EcommerceDbContext dbContext) : IEventPublisher
{
    public Task PublishAsync<TEvent>(string topic, TEvent message, CancellationToken cancellationToken = default)
        where TEvent : IntegrationEvent
    {
        dbContext.OutboxMessages.Add(new OutboxMessage
        {
            Id = message.EventId,
            AggregateId = ResolveAggregateId(message),
            EventType = typeof(TEvent).Name,
            Topic = topic,
            Payload = JsonSerializer.Serialize(message),
            Status = OutboxStatus.Pending,
            CreatedAt = message.OccurredAt
        });

        return Task.CompletedTask;
    }

    private static Guid ResolveAggregateId(IntegrationEvent message) =>
        message switch
        {
            OrderCreatedEvent order => order.OrderId,
            PaymentAuthorizedEvent payment => payment.OrderId,
            ShipmentRequestedEvent shipment => shipment.OrderId,
            NotificationRequestedEvent notification => notification.CustomerId,
            _ => message.EventId
        };
}
