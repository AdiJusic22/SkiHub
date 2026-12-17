using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SkiHub.Api.Security;

namespace SkiHub.Api.Controllers;

[ApiController]
[Route("api/auth")]
[Authorize]
public sealed class AuthController(AuthService auth) : ControllerBase
{
    [AllowAnonymous]
    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.FirstName) || string.IsNullOrWhiteSpace(request.LastName))
            return BadRequest(new { message = "Ime i prezime su obavezni." });
        if (!await auth.RegisterAsync(request))
            return Conflict(new { message = "Korisnik s ovom e-mail adresom već postoji." });
        return StatusCode(StatusCodes.Status201Created, new { message = "Račun je kreiran." });
    }

    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        var result = await auth.LoginAsync(request);
        return result is null ? Unauthorized(new { message = "Neispravna e-mail adresa ili lozinka." }) : Ok(result);
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await auth.LogoutAsync(int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!));
        return NoContent();
    }
}
