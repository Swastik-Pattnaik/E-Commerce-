using Ecommerce.Shared.Events;
using Ecommerce.Shared.Outbox;
using Ecommerce.Shared.Persistence;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Ecommerce.Shared.Tests;

public sealed class OutboxEventPublisherTests
{
    [Fact]
    public async Task PublishAsync_StoresDurableOutboxMessage()
    {
        var options = new DbContextOptionsBuilder<EcommerceDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;

        await using var db = new EcommerceDbContext(options);
        var publisher = new OutboxEventPublisher(db);
        var orderId = Guid.NewGuid();

        await publisher.PublishAsync("orders.created", new OrderCreatedEvent(orderId, Guid.NewGuid(), 25m, "USD"));
        await db.SaveChangesAsync();

        var message = await db.OutboxMessages.SingleAsync();
        Assert.Equal(orderId, message.AggregateId);
        Assert.Equal("orders.created", message.Topic);
        Assert.Equal(OutboxStatus.Pending, message.Status);
    }
}
