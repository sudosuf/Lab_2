using Microsoft.AspNetCore.Mvc;

namespace Audio;

[ApiController]
[Route("api/[controller]")]
public class AuthController(AuthLogic logic) : ControllerBase
{
    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] LoginRequest request)
    {
        var error = logic.ValidateRegistration(request);
        if (error is not null)
            return BadRequest(error);
        if (!await logic.RegisterAsync(request))
            return Conflict("Такое имя пользователя уже занято.");
        return Ok(new { message = "Пользователь зарегистрирован." });
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        var result = await logic.LoginAsync(request);
        if (result is null)
            return Unauthorized();
        return Ok(result);
    }
}
