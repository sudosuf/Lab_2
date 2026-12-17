using Microsoft.EntityFrameworkCore;

namespace Audio;

public record AudioUploadResult(long Id, string FileName, string UploadedAt);
public record LoginResult(string Token, DateTime ExpiresAtUtc);
public record LoginRequest(string? Username, string? Password);
public record AudioUploadRequest(IFormFile? Audio, string? Author, string? Name);

public class AudioUpdateRequest
{
    public string? Name { get; set; }
    public IFormFile? Audio { get; set; }
}

public record AudioInfo(long Id, string FileName, string ContentType, long SizeBytes, string UploadedAt, string Author, string UpdatedAt);

public class AudioUser
{
    public string Username { get; set; } = null!;
    public string PasswordHash { get; set; } = null!;
}

public class AudioFile
{
    public long Id { get; set; }
    public string UserId { get; set; } = null!;
    public string FileName { get; set; } = null!;
    public string ContentType { get; set; } = null!;
    public byte[] Content { get; set; } = null!;
    public string UploadedAt { get; set; } = null!;
    public string? UpdatedAt { get; set; }
    public string Author { get; set; } = null!;
}

public static class DatabaseConfiguration
{
    public static IServiceCollection AddDatabase(this IServiceCollection services)
    {
        services.AddDbContext<AudioDbContext>(options => options.UseSqlite("Data Source=audio.db"));
        services.AddScoped<Database>();
        return services;
    }
}
