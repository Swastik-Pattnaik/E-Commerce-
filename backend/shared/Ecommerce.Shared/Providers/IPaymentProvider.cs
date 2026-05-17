namespace Ecommerce.Shared.Providers;

public interface IPaymentProvider
{
    Task<PaymentAuthorizationResult> AuthorizeAsync(PaymentAuthorizationRequest request, CancellationToken cancellationToken = default);
}

public sealed record PaymentAuthorizationRequest(Guid OrderId, decimal Amount, string Currency, string PaymentToken);

public sealed record PaymentAuthorizationResult(string ProviderReference, string Status);

