using Microsoft.EntityFrameworkCore;
using Microsoft.Data.Sqlite;

namespace Audio;

// Класс Для работы с базой данных.
public class Database(AudioDbContext context)
{
    public void Initialize()
    {
        context.Database.EnsureCreated();
        // EnsureCreated не изменяет существующую базу: добавляем колонку без потери данных.
        using var connection = new SqliteConnection(context.Database.GetConnectionString());
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "PRAGMA table_info(AudioFiles)";
        using var reader = command.ExecuteReader();
        var hasUpdatedAt = false;
        while (reader.Read())
            hasUpdatedAt |= reader.GetString(1) == "UpdatedAt";
        reader.Close();
        if (!hasUpdatedAt)
        {
            command.CommandText = "ALTER TABLE AudioFiles ADD COLUMN UpdatedAt TEXT NULL";
            command.ExecuteNonQuery();
        }
    }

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
            file.Content.Length, file.UploadedAt, file.Author, file.UpdatedAt ?? file.UploadedAt))
        .ToListAsync();

    // Получаем содержимое только того файла, который принадлежит пользователю.
    public Task<AudioFile?> GetAudioFileAsync(long id, string userId) => context.AudioFiles
        .AsNoTracking()
        .FirstOrDefaultAsync(file => file.Id == id && file.UserId == userId);

    
    public async Task<bool> UpdateAudioAsync(long id, string userId, string name, IFormFile? replacement)
    {
        var audio = await context.AudioFiles.FirstOrDefaultAsync(file => file.Id == id && file.UserId == userId);
        if (audio is null) return false;
        audio.FileName = name;
        if (replacement is not null)
        {
            await using var stream = new MemoryStream();
            await replacement.CopyToAsync(stream);
            audio.Content = stream.ToArray();
            audio.ContentType = replacement.ContentType;
        }
        audio.UpdatedAt = DateTime.UtcNow.ToString("O");
        await context.SaveChangesAsync();
        return true;
    }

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

    // Удаляем запись вместе с содержимым аудио только у её владельца.
    public async Task<bool> DeleteAudioAsync(long id, string userId) =>
        await context.AudioFiles.Where(file => file.Id == id && file.UserId == userId).ExecuteDeleteAsync() > 0;

}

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

public static class DatabaseConfiguration
{
    public static IServiceCollection AddDatabase(this IServiceCollection services)
    {
        services.AddDbContext<AudioDbContext>(options => options.UseSqlite("Data Source=audio.db"));
        services.AddScoped<Database>();
        return services;
    }
}