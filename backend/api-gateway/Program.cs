using Ecommerce.Shared.Api;

var builder = WebApplication.CreateBuilder(args);
builder.AddEcommerceDefaults("api-gateway");
builder.Services.AddReverseProxy().LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));

var app = builder.Build();
app.UseEcommerceDefaults();
app.MapReverseProxy().RequireRateLimiting("standard");
app.Run();

