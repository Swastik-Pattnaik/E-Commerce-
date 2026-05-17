using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Ecommerce.Shared.Api;
using Ecommerce.Shared.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);
builder.AddEcommerceDefaults("auth-service");

var app = builder.Build();
app.UseEcommerceDefaults();

app.MapPost("/login", (LoginRequest request, IConfiguration config) =>
{
    if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
    {
        return Results.BadRequest(ApiResponse<object>.Fail("Email and password are required."));
    }

    var key = config["Jwt:Key"] ?? throw new InvalidOperationException("Jwt:Key is required.");
    var credentials = new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)), SecurityAlgorithms.HmacSha256);
    var claims = new[]
    {
        new Claim(JwtRegisteredClaimNames.Sub, request.Email),
        new Claim(JwtRegisteredClaimNames.Email, request.Email),
        new Claim(ClaimTypes.Role, request.Email.EndsWith("@admin.local", StringComparison.OrdinalIgnoreCase) ? "Admin" : "Customer")
    };

    var token = new JwtSecurityToken(
        issuer: config["Jwt:Issuer"] ?? "ecommerce-platform",
        audience: config["Jwt:Audience"] ?? "ecommerce-platform",
        claims: claims,
        expires: DateTime.UtcNow.AddHours(2),
        signingCredentials: credentials);

    return Results.Ok(ApiResponse<object>.Ok(new
    {
        accessToken = new JwtSecurityTokenHandler().WriteToken(token),
        expiresInSeconds = 7200
    }));
});

app.MapPost("/register", async (RegisterRequest request, EcommerceDbContext db, CancellationToken cancellationToken) =>
{
    if (string.IsNullOrWhiteSpace(request.Email) || request.Password.Length < 12)
    {
        return Results.BadRequest(ApiResponse<object>.Fail("Use a valid email and a password of at least 12 characters."));
    }

    var email = request.Email.Trim().ToLowerInvariant();
    var existing = await db.Customers.AsNoTracking().FirstOrDefaultAsync(customer => customer.Email == email, cancellationToken);
    if (existing is not null)
    {
        return Results.Ok(ApiResponse<object>.Ok(new { existing.Id, existing.Email }));
    }

    var customer = new CustomerEntity
    {
        Id = Guid.NewGuid(),
        Email = email,
        FullName = request.FullName.Trim()
    };

    db.Customers.Add(customer);
    await db.SaveChangesAsync(cancellationToken);

    return Results.Created($"/users/{customer.Id}", ApiResponse<object>.Ok(new { customer.Id, customer.Email }));
});

app.Run();

public sealed record LoginRequest(string Email, string Password);
public sealed record RegisterRequest(string Email, string Password, string FullName);
