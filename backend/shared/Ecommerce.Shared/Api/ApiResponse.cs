namespace Ecommerce.Shared.Api;

public sealed record ApiResponse<T>(T? Data, string? Error = null, string? CorrelationId = null)
{
    public static ApiResponse<T> Ok(T data, string? correlationId = null) => new(data, null, correlationId);

    public static ApiResponse<T> Fail(string error, string? correlationId = null) => new(default, error, correlationId);
}

