using Ecommerce.Shared.Events;

namespace Ecommerce.Shared.Messaging;

public interface IEventPublisher
{
    Task PublishAsync<TEvent>(string topic, TEvent message, CancellationToken cancellationToken = default)
        where TEvent : IntegrationEvent;
}

