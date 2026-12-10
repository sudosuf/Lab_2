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

    [HttpGet("users-files")]
    public async Task<IActionResult> GetUsersFiles() => Ok(await logic.GetUsersFilesAsync());

    [HttpGet("users-count")]
    public async Task<IActionResult> GetUsersCount() => Ok(await logic.GetUsersCountsAsync());
}
