namespace Audio;

public record LoginResult(string Token, DateTime ExpiresAtUtc);
public record LoginRequest(string? Username, string? Password);
