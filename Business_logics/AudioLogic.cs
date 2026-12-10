namespace Audio;

public class AudioLogic(Database database)
{
    private const long MaxFileSize = 10 * 1024 * 1024;

    public async Task<(AudioUploadResult? Result, string? Error)> UploadAsync(AudioUploadRequest request, string userId)
    {
        var file = request.Audio;
        if (file is null)
            return (null, "Аудиофайл не передан.");
        if (string.IsNullOrWhiteSpace(request.Author))
            return (null, "Должен быть указан автор.");
        if (file.Length == 0 || file.Length > MaxFileSize)
            return (null, "Размер файла должен быть от 1 байта до 10 МБ.");
        if (!file.ContentType.StartsWith("audio/", StringComparison.OrdinalIgnoreCase))
            return (null, "Ожидается файл с Content-Type audio/*.");

        var fileName = Path.GetFileName(file.FileName.Replace('\\', '/'));
        if (string.IsNullOrWhiteSpace(fileName))
            return (null, "Не указано имя файла.");

        await using var stream = new MemoryStream();
        await file.CopyToAsync(stream);
        var uploadedAt = DateTime.UtcNow.ToString("O");
        var id = await database.AddAudioAsync(userId, fileName, file.ContentType,
            stream.ToArray(), uploadedAt, request.Author.Trim());
        return (new AudioUploadResult(id, fileName, uploadedAt), null);
    }

    public Task<List<AudioInfo>> GetAudioAsync(string userId) => database.GetAudioAsync(userId);
    public Task<List<UserFileInfo>> GetUsersFilesAsync() => database.GetUsersFilesAsync();
    public Task<List<UserFileCount>> GetUsersCountsAsync() => database.GetUsersCountsAsync();
}
