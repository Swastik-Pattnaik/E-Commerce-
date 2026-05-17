using System.Text.Json;
using Confluent.Kafka;
using Ecommerce.Shared.Events;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Ecommerce.Shared.Messaging;

public sealed class KafkaEventPublisher(IConfiguration configuration, ILogger<KafkaEventPublisher> logger) : IKafkaEventPublisher
{
    public async Task PublishAsync<TEvent>(string topic, TEvent message, CancellationToken cancellationToken = default)
        where TEvent : IntegrationEvent
    {
        var payload = JsonSerializer.Serialize(message);
        await PublishRawAsync(topic, message.CorrelationId, payload, cancellationToken);
        logger.LogInformation("Published {EventType} to {Topic}", typeof(TEvent).Name, topic);
    }

    public async Task PublishRawAsync(string topic, string key, string payload, CancellationToken cancellationToken = default)
    {
        var bootstrapServers = configuration["Kafka:BootstrapServers"] ?? "localhost:9092";
        var config = new ProducerConfig
        {
            BootstrapServers = bootstrapServers,
            EnableIdempotence = true,
            Acks = Acks.All,
            MessageSendMaxRetries = 5
        };

        using var producer = new ProducerBuilder<string, string>(config).Build();
        await producer.ProduceAsync(topic, new Message<string, string>
        {
            Key = key,
            Value = payload
        }, cancellationToken);
    }
}
