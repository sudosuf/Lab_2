using Microsoft.AspNetCore.Identity;

namespace AudioApi;

// Здесь находятся оба адреса, связанные с пользователем и авторизацией.
public static class AuthApi
{
    public static void MapEndpoints(WebApplication app)
    {
        // PasswordHasher использует PBKDF2 и случайную соль.
        var passwordHasher = new PasswordHasher<string>();

        // Регистрация: сохраняем имя и хеш пароля, но не сам пароль.
        app.MapPost("/api/auth/register", async (LoginRequest request, Database database) =>
        {
            if (string.IsNullOrWhiteSpace(request.Username) || request.Username.Length > 100 ||
                request.Username != request.Username.Trim())
                return Results.BadRequest("Имя пользователя должно быть непустым, не длиннее 100 символов и без пробелов по краям.");
            if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 8 || request.Password.Length > 100)
                return Results.BadRequest("Пароль должен содержать от 8 до 100 символов.");

            var passwordHash = passwordHasher.HashPassword(request.Username, request.Password);
            await using var connection = database.CreateConnection();
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
            // PRIMARY KEY защищает от дублирования даже при одновременных запросах.
            command.CommandText = "INSERT OR IGNORE INTO Users (Username, PasswordHash) VALUES ($username, $hash);";
            command.Parameters.AddWithValue("$username", request.Username);
            command.Parameters.AddWithValue("$hash", passwordHash);
            if (await command.ExecuteNonQueryAsync() == 0)
                return Results.Conflict("Такое имя пользователя уже занято.");

            return Results.Ok(new { message = "Пользователь зарегистрирован." });
        });

        // При входе ищем хеш в базе и сравниваем с введённым паролем.
        app.MapPost("/api/auth/login", async (LoginRequest request, Database database, JwtService jwtService) =>
        {
            if (string.IsNullOrEmpty(request.Username) || string.IsNullOrEmpty(request.Password) ||
                request.Username.Length > 100 || request.Password.Length > 100)
                return Results.Unauthorized();

            await using var connection = database.CreateConnection();
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
            command.CommandText = "SELECT PasswordHash FROM Users WHERE Username = $username;";
            command.Parameters.AddWithValue("$username", request.Username);
            var passwordHash = await command.ExecuteScalarAsync() as string;
            if (passwordHash is null || passwordHasher.VerifyHashedPassword(request.Username, passwordHash, request.Password)
                == PasswordVerificationResult.Failed)
                return Results.Unauthorized();

            var result = jwtService.CreateToken(request.Username);
            return Results.Ok(new { token = result.Token, expiresAtUtc = result.ExpiresAtUtc });
        });
    }
}

// Модель входящего JSON для регистрации и входа.
public record LoginRequest(string? Username, string? Password);
