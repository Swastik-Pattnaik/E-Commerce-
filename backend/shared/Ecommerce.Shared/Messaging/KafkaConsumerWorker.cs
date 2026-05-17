using System.Text.Json;
using Confluent.Kafka;
using Ecommerce.Shared.Events;
using Ecommerce.Shared.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Ecommerce.Shared.Messaging;

public abstract class KafkaConsumerWorker<TEvent>(
    string topic,
    string consumerGroup,
    IServiceProvider services,
    IConfiguration configuration,
    ILogger logger) : BackgroundService
    where TEvent : IntegrationEvent
{
    protected abstract Task HandleAsync(TEvent message, IServiceProvider scopedServices, CancellationToken cancellationToken);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Yield();

        var consumerConfig = new ConsumerConfig
        {
            BootstrapServers = configuration["Kafka:BootstrapServers"] ?? "localhost:9092",
            GroupId = consumerGroup,
            AutoOffsetReset = AutoOffsetReset.Earliest,
            EnableAutoCommit = false
        };

        using var consumer = new ConsumerBuilder<string, string>(consumerConfig).Build();
        consumer.Subscribe(topic);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var result = consumer.Consume(stoppingToken);
                await ProcessMessageAsync(result, stoppingToken);
                consumer.Commit(result);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Kafka consumer {ConsumerGroup} failed processing {Topic}", consumerGroup, topic);
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }
    }

    private async Task ProcessMessageAsync(ConsumeResult<string, string> result, CancellationToken cancellationToken)
    {
        var message = JsonSerializer.Deserialize<TEvent>(result.Message.Value);
        if (message is null)
        {
            throw new InvalidOperationException($"Unable to deserialize {typeof(TEvent).Name} from {topic}.");
        }

        using var scope = services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<EcommerceDbContext>();
        var messageId = message.EventId.ToString("N");
        var alreadyProcessed = await dbContext.ProcessedMessages
            .AnyAsync(processed => processed.MessageId == messageId && processed.ConsumerGroup == consumerGroup, cancellationToken);

        if (alreadyProcessed)
        {
            return;
        }

        await HandleAsync(message, scope.ServiceProvider, cancellationToken);
        dbContext.ProcessedMessages.Add(new ProcessedMessageEntity
        {
            MessageId = messageId,
            ConsumerGroup = consumerGroup,
            Topic = topic
        });
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
