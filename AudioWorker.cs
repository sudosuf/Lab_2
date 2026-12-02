using System.Security.Claims;

namespace AudioApi;

// Здесь находятся адреса загрузки аудио и получения списка файлов.
public static class AudioWorker
{
    private const long MaxFileSize = 10 * 1024 * 1024; // 10 МБ

    public static void MapEndpoints(WebApplication app)
    {
        // Файл приходит в multipart/form-data в поле file.
        app.MapPost("/api/audio", async (IFormFile file, ClaimsPrincipal user, Database database) =>
        {
            if (file.Length == 0 || file.Length > MaxFileSize)
                return Results.BadRequest("Размер файла должен быть от 1 байта до 10 МБ.");
            if (!file.ContentType.StartsWith("audio/", StringComparison.OrdinalIgnoreCase))
                return Results.BadRequest("Ожидается файл с Content-Type audio/*.");

            var userId = user.FindFirstValue(ClaimTypes.NameIdentifier)!;
            // Оставляем только имя, даже если клиент передал путь.
            var fileName = Path.GetFileName(file.FileName.Replace('\\', '/'));
            if (string.IsNullOrWhiteSpace(fileName))
                return Results.BadRequest("Не указано имя файла.");

            await using var stream = new MemoryStream();
            await file.CopyToAsync(stream);
            var uploadedAt = DateTime.UtcNow.ToString("O");

            await using var connection = database.CreateConnection();
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
            // Параметры передают значения отдельно от SQL-команды.
            command.CommandText = """
                INSERT INTO AudioFiles (UserId, FileName, ContentType, Content, UploadedAt)
                VALUES ($userId, $fileName, $contentType, $content, $uploadedAt);
                SELECT last_insert_rowid();
                """;
            command.Parameters.AddWithValue("$userId", userId);
            command.Parameters.AddWithValue("$fileName", fileName);
            command.Parameters.AddWithValue("$contentType", file.ContentType);
            command.Parameters.AddWithValue("$content", stream.ToArray());
            command.Parameters.AddWithValue("$uploadedAt", uploadedAt);
            var id = (long)(await command.ExecuteScalarAsync())!;
            return Results.Ok(new { id, fileName, uploadedAt });
        }).RequireAuthorization().DisableAntiforgery();

        // Возвращаем метаданные только файлов текущего пользователя, без байтов аудио.
        app.MapGet("/api/audio", async (ClaimsPrincipal user, Database database) =>
        {
            var userId = user.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var files = new List<AudioInfo>();
            await using var connection = database.CreateConnection();
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
            command.CommandText = """
                SELECT Id, FileName, ContentType, length(Content), UploadedAt
                FROM AudioFiles WHERE UserId = $userId ORDER BY Id DESC;
                """;
            command.Parameters.AddWithValue("$userId", userId);
            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                files.Add(new AudioInfo(reader.GetInt64(0), reader.GetString(1),
                    reader.GetString(2), reader.GetInt64(3), reader.GetString(4)));
            }
            return Results.Ok(files);
        }).RequireAuthorization();

        // INNER JOIN соединяет пользователей с их файлами.
        // Пользователи без файлов в такой список не попадут.
        app.MapGet("/api/audio/users-files", async (Database database) =>
        {
            var result = new List<object>();
            await using var connection = database.CreateConnection();
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
            command.CommandText = """
                SELECT Users.Username, AudioFiles.FileName
                FROM Users
                INNER JOIN AudioFiles ON Users.Username = AudioFiles.UserId
                ORDER BY Users.Username, AudioFiles.Id;
                """;

            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                result.Add(new { username = reader.GetString(0), fileName = reader.GetString(1) });
            }
            return Results.Ok(result);
        }).RequireAuthorization();

        // LEFT JOIN оставляет в результате и пользователей без файлов.
        // COUNT считает файлы каждого пользователя, GROUP BY объединяет их в одну строку.
        app.MapGet("/api/audio/users-count", async (Database database) =>
        {
            var result = new List<object>();
            await using var connection = database.CreateConnection();
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
            command.CommandText = """
                SELECT Users.Username, COUNT(AudioFiles.Id)
                FROM Users
                LEFT JOIN AudioFiles ON Users.Username = AudioFiles.UserId
                GROUP BY Users.Username
                ORDER BY Users.Username;
                """;

            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                result.Add(new { username = reader.GetString(0), fileCount = reader.GetInt64(1) });
            }
            return Results.Ok(result);
        }).RequireAuthorization();
    }
}

// Модель элемента списка файлов в ответе API.
public record AudioInfo(long Id, string FileName, string ContentType, long SizeBytes, string UploadedAt);
