using System.Text.Json;
using Ecommerce.Shared.Outbox;
using Microsoft.EntityFrameworkCore;

namespace Ecommerce.Shared.Persistence;

public sealed class EcommerceDbContext(DbContextOptions<EcommerceDbContext> options) : DbContext(options)
{
    public DbSet<CustomerEntity> Customers => Set<CustomerEntity>();
    public DbSet<ProductEntity> Products => Set<ProductEntity>();
    public DbSet<OrderEntity> Orders => Set<OrderEntity>();
    public DbSet<OrderItemEntity> OrderItems => Set<OrderItemEntity>();
    public DbSet<PaymentEntity> Payments => Set<PaymentEntity>();
    public DbSet<ShipmentEntity> Shipments => Set<ShipmentEntity>();
    public DbSet<ProcessedMessageEntity> ProcessedMessages => Set<ProcessedMessageEntity>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("public");

        modelBuilder.Entity<CustomerEntity>(entity =>
        {
            entity.ToTable("customers");
            entity.HasKey(customer => customer.Id);
            entity.Property(customer => customer.Id).HasColumnName("id");
            entity.Property(customer => customer.Email).HasColumnName("email").IsRequired();
            entity.Property(customer => customer.FullName).HasColumnName("full_name").IsRequired();
            entity.Property(customer => customer.CreatedAt).HasColumnName("created_at");
            entity.HasIndex(customer => customer.Email).IsUnique();
        });

        modelBuilder.Entity<ProductEntity>(entity =>
        {
            entity.ToTable("products");
            entity.HasKey(product => product.Id);
            entity.Property(product => product.Id).HasColumnName("id");
            entity.Property(product => product.Sku).HasColumnName("sku").IsRequired();
            entity.Property(product => product.Name).HasColumnName("name").IsRequired();
            entity.Property(product => product.Category).HasColumnName("category").IsRequired();
            entity.Property(product => product.Price).HasColumnName("price").HasPrecision(18, 2);
            entity.Property(product => product.Currency).HasColumnName("currency").HasMaxLength(3);
            entity.Property(product => product.Stock).HasColumnName("stock");
            entity.Property(product => product.CreatedAt).HasColumnName("created_at");
            entity.Property(product => product.Version).HasColumnName("version").IsConcurrencyToken();
            entity.HasIndex(product => product.Sku).IsUnique();
            entity.HasIndex(product => product.Category);
        });

        modelBuilder.Entity<OrderEntity>(entity =>
        {
            entity.ToTable("orders");
            entity.HasKey(order => order.Id);
            entity.Property(order => order.Id).HasColumnName("id");
            entity.Property(order => order.CustomerId).HasColumnName("customer_id");
            entity.Property(order => order.Status).HasColumnName("status").IsRequired();
            entity.Property(order => order.Total).HasColumnName("total").HasPrecision(18, 2);
            entity.Property(order => order.Currency).HasColumnName("currency").HasMaxLength(3);
            entity.Property(order => order.IdempotencyKey).HasColumnName("idempotency_key");
            entity.Property(order => order.CreatedAt).HasColumnName("created_at");
            entity.Property(order => order.UpdatedAt).HasColumnName("updated_at");
            entity.Property(order => order.Version).HasColumnName("version").IsConcurrencyToken();
            entity.HasMany(order => order.Items).WithOne(item => item.Order).HasForeignKey(item => item.OrderId);
            entity.HasIndex(order => new { order.CustomerId, order.CreatedAt });
            entity.HasIndex(order => new { order.Status, order.CreatedAt });
            entity.HasIndex(order => order.IdempotencyKey).IsUnique();
        });

        modelBuilder.Entity<OrderItemEntity>(entity =>
        {
            entity.ToTable("order_items");
            entity.HasKey(item => item.Id);
            entity.Property(item => item.Id).HasColumnName("id");
            entity.Property(item => item.OrderId).HasColumnName("order_id");
            entity.Property(item => item.ProductId).HasColumnName("product_id");
            entity.Property(item => item.Quantity).HasColumnName("quantity");
            entity.Property(item => item.UnitPrice).HasColumnName("unit_price").HasPrecision(18, 2);
            entity.HasIndex(item => item.OrderId);
        });

        modelBuilder.Entity<PaymentEntity>(entity =>
        {
            entity.ToTable("payments");
            entity.HasKey(payment => payment.Id);
            entity.Property(payment => payment.Id).HasColumnName("id");
            entity.Property(payment => payment.OrderId).HasColumnName("order_id");
            entity.Property(payment => payment.Provider).HasColumnName("provider").IsRequired();
            entity.Property(payment => payment.Status).HasColumnName("status").IsRequired();
            entity.Property(payment => payment.Amount).HasColumnName("amount").HasPrecision(18, 2);
            entity.Property(payment => payment.Currency).HasColumnName("currency").HasMaxLength(3);
            entity.Property(payment => payment.ProviderReference).HasColumnName("provider_reference");
            entity.Property(payment => payment.IdempotencyKey).HasColumnName("idempotency_key");
            entity.Property(payment => payment.CreatedAt).HasColumnName("created_at");
            entity.Property(payment => payment.Version).HasColumnName("version").IsConcurrencyToken();
            entity.HasIndex(payment => payment.OrderId);
            entity.HasIndex(payment => payment.IdempotencyKey).IsUnique();
        });

        modelBuilder.Entity<ShipmentEntity>(entity =>
        {
            entity.ToTable("shipments");
            entity.HasKey(shipment => shipment.Id);
            entity.Property(shipment => shipment.Id).HasColumnName("id");
            entity.Property(shipment => shipment.OrderId).HasColumnName("order_id");
            entity.Property(shipment => shipment.Provider).HasColumnName("provider").IsRequired();
            entity.Property(shipment => shipment.Status).HasColumnName("status").IsRequired();
            entity.Property(shipment => shipment.TrackingNumber).HasColumnName("tracking_number");
            entity.Property(shipment => shipment.DestinationCountry).HasColumnName("destination_country").HasMaxLength(2);
            entity.Property(shipment => shipment.IdempotencyKey).HasColumnName("idempotency_key");
            entity.Property(shipment => shipment.CreatedAt).HasColumnName("created_at");
            entity.Property(shipment => shipment.Version).HasColumnName("version").IsConcurrencyToken();
            entity.HasIndex(shipment => shipment.OrderId);
            entity.HasIndex(shipment => shipment.IdempotencyKey).IsUnique();
        });

        modelBuilder.Entity<OutboxMessage>(entity =>
        {
            entity.ToTable("outbox_messages");
            entity.HasKey(message => message.Id);
            entity.Property(message => message.Id).HasColumnName("id");
            entity.Property(message => message.AggregateId).HasColumnName("aggregate_id");
            entity.Property(message => message.EventType).HasColumnName("event_type");
            entity.Property(message => message.Topic).HasColumnName("topic");
            entity.Property(message => message.Payload).HasColumnName("payload").HasColumnType("jsonb");
            entity.Property(message => message.Status).HasColumnName("status");
            entity.Property(message => message.RetryCount).HasColumnName("retry_count");
            entity.Property(message => message.CreatedAt).HasColumnName("created_at");
            entity.Property(message => message.ProcessedAt).HasColumnName("processed_at");
            entity.Property(message => message.LastError).HasColumnName("last_error");
            entity.HasIndex(message => new { message.Status, message.CreatedAt });
        });

        modelBuilder.Entity<ProcessedMessageEntity>(entity =>
        {
            entity.ToTable("processed_messages");
            entity.HasKey(message => message.MessageId);
            entity.Property(message => message.MessageId).HasColumnName("message_id");
            entity.Property(message => message.ConsumerGroup).HasColumnName("consumer_group");
            entity.Property(message => message.Topic).HasColumnName("topic");
            entity.Property(message => message.ProcessedAt).HasColumnName("processed_at");
            entity.HasIndex(message => new { message.ConsumerGroup, message.Topic });
        });

        SeedProducts(modelBuilder);
    }

    private static void SeedProducts(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ProductEntity>().HasData(
            new ProductEntity { Id = Guid.Parse("11111111-1111-1111-1111-111111111111"), Sku = "AUDIO-NCH-001", Name = "Noise-cancelling Headphones", Category = "Audio", Price = 199.99m, Currency = "USD", Stock = 250 },
            new ProductEntity { Id = Guid.Parse("22222222-2222-2222-2222-222222222222"), Sku = "BAGS-TRV-001", Name = "Travel Backpack", Category = "Bags", Price = 89.99m, Currency = "USD", Stock = 500 },
            new ProductEntity { Id = Guid.Parse("33333333-3333-3333-3333-333333333333"), Sku = "HOME-LMP-001", Name = "Smart Desk Lamp", Category = "Home", Price = 59.99m, Currency = "USD", Stock = 180 });

        modelBuilder.Entity<CustomerEntity>().HasData(
            new CustomerEntity { Id = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"), Email = "demo@customer.local", FullName = "Demo Customer" },
            new CustomerEntity { Id = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"), Email = "admin@admin.local", FullName = "Admin User" });
    }
}

public sealed class CustomerEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Email { get; set; } = "";
    public string FullName { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class ProductEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Sku { get; set; } = "";
    public string Name { get; set; } = "";
    public string Category { get; set; } = "";
    public decimal Price { get; set; }
    public string Currency { get; set; } = "USD";
    public int Stock { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public long Version { get; set; }
}

public sealed class OrderEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CustomerId { get; set; }
    public string Status { get; set; } = "Created";
    public decimal Total { get; set; }
    public string Currency { get; set; } = "USD";
    public string IdempotencyKey { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
    public long Version { get; set; }
    public List<OrderItemEntity> Items { get; set; } = [];
}

public sealed class OrderItemEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OrderId { get; set; }
    public Guid ProductId { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public OrderEntity? Order { get; set; }
}

public sealed class PaymentEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OrderId { get; set; }
    public string Provider { get; set; } = "";
    public string Status { get; set; } = "Authorized";
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "USD";
    public string? ProviderReference { get; set; }
    public string IdempotencyKey { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public long Version { get; set; }
}

public sealed class ShipmentEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OrderId { get; set; }
    public string Provider { get; set; } = "";
    public string Status { get; set; } = "LabelCreated";
    public string? TrackingNumber { get; set; }
    public string DestinationCountry { get; set; } = "";
    public string IdempotencyKey { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public long Version { get; set; }
}

public sealed class ProcessedMessageEntity
{
    public string MessageId { get; set; } = "";
    public string ConsumerGroup { get; set; } = "";
    public string Topic { get; set; } = "";
    public DateTimeOffset ProcessedAt { get; set; } = DateTimeOffset.UtcNow;
}
