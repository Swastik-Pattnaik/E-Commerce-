namespace Ecommerce.Shared.Providers;

public interface IShippingProvider
{
    Task<ShippingLabelResult> CreateLabelAsync(ShippingLabelRequest request, CancellationToken cancellationToken = default);
}

public sealed record ShippingLabelRequest(Guid OrderId, string DestinationCountry, string PostalCode);

public sealed record ShippingLabelResult(string TrackingNumber, string Status);

