using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PersonelTakip.Api.Auth;
using PersonelTakip.Api.Dtos;
using PersonelTakip.Api.Services;

namespace PersonelTakip.Api.Controllers;

// Giriş uç noktaları
[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _service;

    public AuthController(IAuthService service)
    {
        _service = service;
    }

    // POST api/auth/login  -> e-posta + şifre ile giriş, token döner
    [HttpPost("login")]
    [AllowAnonymous]                       // giriş yapmamış kişi de çağırabilir
    public async Task<ActionResult<LoginResponse>> Login(LoginRequest request)
    {
        var result = await _service.LoginAsync(request);
        if (result is null)
            return Unauthorized(new { error = "E-posta veya şifre hatalı." });   // 401
        return Ok(result);
    }

    // GET api/auth/me  -> token sahibi kullanıcının bilgisi
    [HttpGet("me")]
    [Authorize]                            // geçerli token şart
    public async Task<ActionResult<UserDto>> Me()
    {
        var user = await _service.GetUserAsync(User.GetUserId());
        if (user is null) return Unauthorized();
        return Ok(user);
    }
}
