using DocShare.Application.DTO;
using DocShare.Application.Users;
using DocShare.WebApi.ServiceBuilders;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace DocShare.WebApi.Controllers;

[Route("api/auth")]
[AllowAnonymous]
[EnableRateLimiting(RateLimitingService.SignInPolicy)]
public class AuthController : BaseController
{
    private readonly AuthService _authService;

    public AuthController(AuthService authService)
    {
        _authService = authService;
    }

    [HttpPost("login")]
    public Task<AuthResponse> Login([FromBody] AuthRequest request, CancellationToken cancellationToken)
        => _authService.Login(request, cancellationToken);

    [HttpPost("register")]
    public Task<AuthResponse> Register([FromBody] RegisterRequest request, CancellationToken cancellationToken)
        => _authService.Register(request, cancellationToken);
}
