using Microsoft.Data.Sqlite;

namespace AudioApi;

// Настройка подключения и создание таблиц находятся в одном месте.
public class Database
{
    private const string ConnectionString = "Data Source=audio.db";

    // Вызывающий код отвечает за закрытие соединения через using / await using.
    public SqliteConnection CreateConnection() => new(ConnectionString);

    public void Initialize()
    {
        using var connection = CreateConnection();
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            CREATE TABLE IF NOT EXISTS Users (
                Username TEXT PRIMARY KEY NOT NULL,
                PasswordHash TEXT NOT NULL
            );
            CREATE TABLE IF NOT EXISTS AudioFiles (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                UserId TEXT NOT NULL,
                FileName TEXT NOT NULL,
                ContentType TEXT NOT NULL,
                Content BLOB NOT NULL,
                UploadedAt TEXT NOT NULL
            );
            """;
        command.ExecuteNonQuery();
    }
}

public static class DatabaseConfiguration
{
    public static IServiceCollection AddDatabase(this IServiceCollection services)
    {
        // Сам класс настроек общий, но каждое обращение создаёт своё соединение.
        services.AddSingleton<Database>();
        return services;
    }
}
