using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

namespace AudioApi;

// Сервис создаёт токен после успешной проверки пароля.
public class JwtService
{
    public const string Issuer = "AudioApi";
    public const string Audience = "AudioApiUsers";
    private readonly SymmetricSecurityKey signingKey;

    public JwtService(IConfiguration configuration)
    {
        // В реальном приложении ключ нужно хранить вне репозитория.
        var key = configuration["Jwt:Key"] ?? throw new InvalidOperationException("Не задан Jwt:Key");
        signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key));
    }

    public SymmetricSecurityKey SigningKey => signingKey;

    public (string Token, DateTime ExpiresAtUtc) CreateToken(string username)
    {
        // По имени в токене определяем владельца загруженных файлов.
        var claims = new[] { new Claim(ClaimTypes.NameIdentifier, username) };
        var expires = DateTime.UtcNow.AddHours(1);
        var token = new JwtSecurityToken(
            issuer: Issuer,
            audience: Audience,
            claims: claims,
            expires: expires,
            signingCredentials: new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256));
        return (new JwtSecurityTokenHandler().WriteToken(token), expires);
    }
}

public static class JwtConfiguration
{
    public static IServiceCollection AddJwtService(this IServiceCollection services, IConfiguration configuration)
    {
        // Один и тот же ключ используется для создания и проверки токенов.
        var jwtService = new JwtService(configuration);
        services.AddSingleton(jwtService);
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = JwtService.Issuer,
                    ValidateAudience = true,
                    ValidAudience = JwtService.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = jwtService.SigningKey,
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.Zero
                };
            });
        services.AddAuthorization();
        return services;
    }
}
