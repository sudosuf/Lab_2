using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AudioApi;

// Здесь находятся адреса загрузки аудио и получения списка файлов.
[ApiController]
[Authorize]
[Route("api/[controller]")]
public class AudioController : ControllerBase
{
    private const long MaxFileSize = 10 * 1024 * 1024; // 10 МБ

    [HttpPost("audio")]
    public async Task<IActionResult> UploadAudio([FromForm] AudioUploadRequest request, [FromServices] Database database)
    {
        var file = request.Audio;
        if (file is null)
            return BadRequest("Аудиофайл не передан.");
        if (string.IsNullOrWhiteSpace(request.Author))
            return BadRequest("Должен быть указан автор.");
        if (file.Length == 0 || file.Length > MaxFileSize)
            return BadRequest("Размер файла должен быть от 1 байта до 10 МБ.");
        if (!file.ContentType.StartsWith("audio/", StringComparison.OrdinalIgnoreCase))
            return BadRequest("Ожидается файл с Content-Type audio/*.");

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var fileName = Path.GetFileName(file.FileName.Replace('\\', '/'));
        if (string.IsNullOrWhiteSpace(fileName))
            return BadRequest("Не указано имя файла.");

        await using var stream = new MemoryStream();
        await file.CopyToAsync(stream);
        var uploadedAt = DateTime.UtcNow.ToString("O");

        var audio = new AudioFile
        {
            UserId = userId,
            FileName = fileName,
            ContentType = file.ContentType,
            Content = stream.ToArray(),
            UploadedAt = uploadedAt,
            Author = request.Author.Trim()
        };
        database.AudioFiles.Add(audio);
        await database.SaveChangesAsync();
        return Ok(new { id = audio.Id, fileName, uploadedAt });
    }

    // Возвращаем метаданные только файлов текущего пользователя, без байтов аудио.
    [HttpGet("audio")]
    public async Task<IActionResult> GetAudio([FromServices] Database database)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var files = await database.AudioFiles
            .Where(file => file.UserId == userId)
            .OrderByDescending(file => file.Id)
            .Select(file => new AudioInfo(file.Id, file.FileName, file.ContentType,
                file.Content.Length, file.UploadedAt, file.Author))
            .ToListAsync();
        return Ok(files);
    }

    // INNER JOIN исключает пользователей без файлов.
    [HttpGet("users-files")]
    public async Task<IActionResult> GetUsersFiles([FromServices] Database database)
    {
        var result = await (from user in database.Users
                            join file in database.AudioFiles on user.Username equals file.UserId
                            orderby user.Username, file.Id
                            select new { username = user.Username, fileName = file.FileName })
            .ToListAsync();
        return Ok(result);
    }

    // Подсчитываем файлы каждого пользователя, включая пользователей без файлов.
    [HttpGet("users-count")]
    public async Task<IActionResult> GetUsersCount([FromServices] Database database)
    {
        var result = await database.Users
            .OrderBy(user => user.Username)
            .Select(user => new
            {
                username = user.Username,
                fileCount = database.AudioFiles.LongCount(file => file.UserId == user.Username)
            })
            .ToListAsync();
        return Ok(result);
    }
}

public class AudioUploadRequest
{
    public IFormFile? Audio { get; set; }
    public string? Author { get; set; }
}

// Модель элемента списка файлов в ответе API.
public record AudioInfo(long Id, string FileName, string ContentType, long SizeBytes, string UploadedAt, string Author);
