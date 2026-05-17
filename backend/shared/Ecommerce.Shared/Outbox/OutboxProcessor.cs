using Ecommerce.Shared.Messaging;
using Ecommerce.Shared.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Ecommerce.Shared.Outbox;

public sealed class OutboxProcessor(IServiceProvider services, ILogger<OutboxProcessor> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await PublishBatchAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Outbox processor failed.");
            }

            await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
        }
    }

    private async Task PublishBatchAsync(CancellationToken cancellationToken)
    {
        using var scope = services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<EcommerceDbContext>();
        var publisher = scope.ServiceProvider.GetRequiredService<IKafkaEventPublisher>();

        var messages = await dbContext.OutboxMessages
            .Where(message => message.Status == OutboxStatus.Pending || (message.Status == OutboxStatus.Failed && message.RetryCount < 5))
            .OrderBy(message => message.CreatedAt)
            .Take(25)
            .ToListAsync(cancellationToken);

        foreach (var message in messages)
        {
            try
            {
                await publisher.PublishRawAsync(message.Topic, message.Id.ToString("N"), message.Payload, cancellationToken);
                message.Status = OutboxStatus.Processed;
                message.ProcessedAt = DateTimeOffset.UtcNow;
                message.LastError = null;
            }
            catch (Exception ex)
            {
                message.RetryCount++;
                message.Status = OutboxStatus.Failed;
                message.LastError = ex.Message;
                logger.LogWarning(ex, "Failed publishing outbox message {MessageId} to {Topic}", message.Id, message.Topic);
            }
        }

        if (messages.Count > 0)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }
}
