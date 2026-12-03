using Microsoft.EntityFrameworkCore;

namespace AudioApi;

// Контекст сопоставлен с существующими таблицами SQLite.
public class Database(DbContextOptions<Database> options) : DbContext(options)
{
    public DbSet<AudioUser> Users => Set<AudioUser>();
    public DbSet<AudioFile> AudioFiles => Set<AudioFile>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AudioUser>().HasKey(user => user.Username);
        modelBuilder.Entity<AudioUser>().Property(user => user.Username).ValueGeneratedNever();
    }
}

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
    public string Author { get; set; } = null!;
}

public static class DatabaseConfiguration
{
    public static IServiceCollection AddDatabase(this IServiceCollection services)
    {
        services.AddDbContext<Database>(options => options.UseSqlite("Data Source=audio.db"));
        return services;
    }
}
