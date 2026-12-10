using Microsoft.AspNetCore.Identity;

namespace Audio;

public class AuthLogic(Database database, JwtService jwtService)
{
    private static readonly PasswordHasher<string> PasswordHasher = new();

    public string? ValidateRegistration(LoginRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Username))
            return "Имя пользователя должно быть непустым, не длиннее 100 символов и без пробелов по краям.";
        if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 8)
            return "Пароль должен содержать от 8 до 100 символов.";
        return null;
    }

    public async Task<bool> RegisterAsync(LoginRequest request)
    {
        var passwordHash = PasswordHasher.HashPassword(request.Username!, request.Password!);
        return await database.AddUserAsync(request.Username!, passwordHash);
    }

    public async Task<LoginResult?> LoginAsync(LoginRequest request)
    {
        if (string.IsNullOrEmpty(request.Username) || string.IsNullOrEmpty(request.Password) ||
            request.Username.Length > 100 || request.Password.Length > 100)
            return null;

        var passwordHash = await database.GetPasswordHashAsync(request.Username);
        if (passwordHash is null || PasswordHasher.VerifyHashedPassword(request.Username, passwordHash, request.Password)
            == PasswordVerificationResult.Failed)
            return null;

        var result = jwtService.CreateToken(request.Username);
        return new LoginResult(result.Token, result.ExpiresAtUtc);
    }
}
