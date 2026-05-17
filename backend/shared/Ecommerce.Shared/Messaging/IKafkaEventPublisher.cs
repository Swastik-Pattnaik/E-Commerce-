using Ecommerce.Shared.Events;

namespace Ecommerce.Shared.Messaging;

public interface IKafkaEventPublisher
{
    Task PublishAsync<TEvent>(string topic, TEvent message, CancellationToken cancellationToken = default)
        where TEvent : IntegrationEvent;

    Task PublishRawAsync(string topic, string key, string payload, CancellationToken cancellationToken = default);
}
