using System.IdentityModel.Tokens.Jwt;
using Microsoft.IdentityModel.Tokens;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

namespace Audio;

// Сервис создаёт токен после успешной проверки пароля.
public class JwtService
{
    public const string Issuer = "AudioApi";
    public const string Audience = "AudioApiUsers";
    private readonly SymmetricSecurityKey signingKey;

    public JwtService(IConfiguration configuration)
    {
        // Загружаем ключ для шифрования
        var key = configuration["Jwt:Key"] ?? throw new InvalidOperationException("Не задан Jwt:Key");
        var keyBytes = Encoding.UTF8.GetBytes(key);
        if (keyBytes.Length < 32)
            throw new InvalidOperationException("Jwt:Key должен содержать не менее 32 байт в кодировке UTF-8 для HS256.");
        signingKey = new SymmetricSecurityKey(keyBytes);
    }

    public SymmetricSecurityKey SigningKey => signingKey; //Обертка для ключа шифрования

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
                    IssuerSigningKey = jwtService.SigningKey, //Шифруем ключем
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.Zero
                };
            });
        services.AddAuthorization();
        return services;
    }
}
