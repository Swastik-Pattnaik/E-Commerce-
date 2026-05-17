using Ecommerce.Shared.Api;
using Xunit;

namespace Ecommerce.Shared.Tests;

public sealed class ApiResponseTests
{
    [Fact]
    public void Ok_WrapsDataWithoutError()
    {
        var response = ApiResponse<string>.Ok("ready", "correlation-1");

        Assert.Equal("ready", response.Data);
        Assert.Null(response.Error);
        Assert.Equal("correlation-1", response.CorrelationId);
    }
}
