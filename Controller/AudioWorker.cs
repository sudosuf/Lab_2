using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Audio;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class AudioController(AudioLogic logic) : ControllerBase
{
    [HttpPost("audio")]
    public async Task<IActionResult> UploadAudio([FromForm] AudioUploadRequest request)
    {
        var (result, error) = await logic.UploadAsync(request, User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        if (error is not null)
            return BadRequest(error);
        return Ok(result);
    }

    [HttpGet("audio")]
    public async Task<IActionResult> GetAudio() =>
        Ok(await logic.GetAudioAsync(User.FindFirstValue(ClaimTypes.NameIdentifier)!));

    // Скачивание доступно только владельцу файла с действующим токеном.
    [HttpGet("audio/{id:long}/download")]
    public async Task<IActionResult> DownloadAudio(long id)
    {
        var audio = await logic.GetAudioFileAsync(id, User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        return audio is null ? NotFound() : File(audio.Content, audio.ContentType, audio.FileName);
    }

    [HttpPut("audio/{id:long}")]
    public async Task<IActionResult> UpdateAudio(long id, [FromForm] AudioUpdateRequest request)
    {
        var (found, error) = await logic.UpdateAsync(id, request, User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        if (error is not null) return BadRequest(error);
        return found ? NoContent() : NotFound();
    }

    [HttpGet("users-files")]
    public async Task<IActionResult> GetUsersFiles() => Ok(await logic.GetUsersFilesAsync());

    [HttpGet("users-count")]
    public async Task<IActionResult> GetUsersCount() => Ok(await logic.GetUsersCountsAsync());
    // Чужой и несуществующий файл одинаково возвращают 404.
    [HttpDelete("audio/{id:long}")]
    public async Task<IActionResult> DeleteAudio(long id) =>
        await logic.DeleteAudioAsync(id, User.FindFirstValue(ClaimTypes.NameIdentifier)!) ? NoContent() : NotFound();

}
