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

        var fileName = request.Name?.Trim() ?? Path.GetFileName(file.FileName.Replace('\\', '/'));
        if (string.IsNullOrWhiteSpace(fileName))
            return (null, "Не указано имя файла.");
        if (fileName.Length > 200)
            return (null, "Название не должно превышать 200 символов.");

        await using var stream = new MemoryStream();
        await file.CopyToAsync(stream);
        var uploadedAt = DateTime.UtcNow.ToString("O");
        var id = await database.AddAudioAsync(userId, fileName, file.ContentType,
            stream.ToArray(), uploadedAt, request.Author.Trim());
        return (new AudioUploadResult(id, fileName, uploadedAt), null);
    }

    public Task<List<AudioInfo>> GetAudioAsync(string userId) => database.GetAudioAsync(userId);
    public Task<AudioFile?> GetAudioFileAsync(long id, string userId) => database.GetAudioFileAsync(id, userId);
    public async Task<(bool Found, string? Error)> UpdateAsync(long id, AudioUpdateRequest request, string userId)
    {
        var name = request.Name?.Trim();
        if (string.IsNullOrWhiteSpace(name) || name.Length > 200)
            return (false, "Название должно содержать от 1 до 200 символов.");
        if (request.Audio is { } file && (file.Length == 0 || file.Length > MaxFileSize ||
            !file.ContentType.StartsWith("audio/", StringComparison.OrdinalIgnoreCase)))
            return (false, "Выберите аудиофайл размером до 10 МБ.");
        return (await database.UpdateAudioAsync(id, userId, name, request.Audio), null);
    }
    public Task<List<UserFileInfo>> GetUsersFilesAsync() => database.GetUsersFilesAsync();
    public Task<List<UserFileCount>> GetUsersCountsAsync() => database.GetUsersCountsAsync();
    public Task<bool> DeleteAudioAsync(long id, string userId) => database.DeleteAudioAsync(id, userId);
}
