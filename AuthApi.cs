using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace AudioApi;

// Здесь находятся адреса регистрации и авторизации пользователей.
[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private static readonly PasswordHasher<string> PasswordHasher = new();

    // Регистрация: сохраняем имя и хеш пароля, но не сам пароль.
    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] LoginRequest request, [FromServices] Database database)
    {
        if (string.IsNullOrWhiteSpace(request.Username) || request.Username.Length > 100 ||
            request.Username != request.Username.Trim())
            return BadRequest("Имя пользователя должно быть непустым, не длиннее 100 символов и без пробелов по краям.");
        if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 8 || request.Password.Length > 100)
            return BadRequest("Пароль должен содержать от 8 до 100 символов.");

        var passwordHash = PasswordHasher.HashPassword(request.Username, request.Password);
        database.Users.Add(new AudioUser { Username = request.Username, PasswordHash = passwordHash });
        try
        {
            await database.SaveChangesAsync();
        }
        // Первичный ключ защищает и от одновременной регистрации одного имени.
        catch (DbUpdateException ex) when (ex.InnerException is SqliteException { SqliteExtendedErrorCode: 1555 or 2067 })
        {
            return Conflict("Такое имя пользователя уже занято.");
        }

        return Ok(new { message = "Пользователь зарегистрирован." });
    }

    // При входе ищем хеш в базе и сравниваем с введённым паролем.
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, [FromServices] Database database,
        [FromServices] JwtService jwtService)
    {
        if (string.IsNullOrEmpty(request.Username) || string.IsNullOrEmpty(request.Password) ||
            request.Username.Length > 100 || request.Password.Length > 100)
            return Unauthorized();

        var passwordHash = await database.Users
            .Where(user => user.Username == request.Username)
            .Select(user => user.PasswordHash)
            .FirstOrDefaultAsync();
        if (passwordHash is null || PasswordHasher.VerifyHashedPassword(request.Username, passwordHash, request.Password)
            == PasswordVerificationResult.Failed)
            return Unauthorized();

        var result = jwtService.CreateToken(request.Username);
        return Ok(new { token = result.Token, expiresAtUtc = result.ExpiresAtUtc });
    }
}

// Модель входящего JSON для регистрации и входа.
public record LoginRequest(string? Username, string? Password);
