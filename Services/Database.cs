using Microsoft.EntityFrameworkCore;
using Microsoft.Data.Sqlite;

namespace Audio;

// Класс Для работы с базой данных.
public class Database(AudioDbContext context)
{
    public void Initialize() => context.Database.EnsureCreated();

    // Регестрация пользователя в базе
    public async Task<bool> AddUserAsync(string username, string passwordHash)
    {
        context.Users.Add(new AudioUser { Username = username, PasswordHash = passwordHash });
        try
        {
            await context.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqliteException { SqliteExtendedErrorCode: 1555 or 2067 })
        {
            return false;
        }
    }

    //Получаем хеш пароля пользователя для проверки при входе
    public Task<string?> GetPasswordHashAsync(string username) => context.Users
        .Where(user => user.Username == username)
        .Select(user => user.PasswordHash)
        .FirstOrDefaultAsync();

    // Добавляем аудио и автора в базу
    public async Task<long> AddAudioAsync(string userId, string fileName, string contentType,
        byte[] content, string uploadedAt, string author)
    {
        var audio = new AudioFile
        {
            UserId = userId,
            FileName = fileName,
            ContentType = contentType,
            Content = content,
            UploadedAt = uploadedAt,
            Author = author
        };
        context.AudioFiles.Add(audio);
        await context.SaveChangesAsync();
        return audio.Id;
    }

    // Получаем данные о загруженных пользователем аудио (список)
    public Task<List<AudioInfo>> GetAudioAsync(string userId) => context.AudioFiles
        .Where(file => file.UserId == userId)
        .OrderByDescending(file => file.Id)
        .Select(file => new AudioInfo(file.Id, file.FileName, file.ContentType,
            file.Content.Length, file.UploadedAt, file.Author))
        .ToListAsync();

    // Получаем список пользователей с их загруженными аудио
    public Task<List<UserFileInfo>> GetUsersFilesAsync() =>
        (from user in context.Users
         join file in context.AudioFiles on user.Username equals file.UserId
         orderby user.Username, file.Id
         select new UserFileInfo(user.Username, file.FileName)).ToListAsync();

    // Получает список пользователя с количеством загруженных аудио
    public Task<List<UserFileCount>> GetUsersCountsAsync() => context.Users
        .OrderBy(user => user.Username)
        .Select(user => new UserFileCount(user.Username,
            context.AudioFiles.LongCount(file => file.UserId == user.Username)))
        .ToListAsync();
}

public record UserFileInfo(string Username, string FileName);
public record UserFileCount(string Username, long FileCount);

// Создаем контекст для работы с таблицами SQLite. (регистрируем таблицы с которыми работаем)
public class AudioDbContext(DbContextOptions<AudioDbContext> options) : DbContext(options)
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
        services.AddDbContext<AudioDbContext>(options => options.UseSqlite("Data Source=audio.db"));
        services.AddScoped<Database>();
        return services;
    }
}
