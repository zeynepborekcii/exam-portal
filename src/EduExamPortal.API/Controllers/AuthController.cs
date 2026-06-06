using System.Security.Claims;
using EduExamPortal.Application.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EduExamPortal.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class AuthController(IAuthService authService) : ControllerBase
{
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<LoginResponse>> Login(
        [FromBody] LoginRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await authService.LoginAsync(request.Email, request.Password, cancellationToken);
            return Ok(new LoginResponse(result.Token, result.User));
        }
        catch (InvalidLoginException exception)
        {
            return Unauthorized(new ErrorResponse(exception.Message));
        }
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<ActionResult<AuthUserDto>> Me(CancellationToken cancellationToken)
    {
        var userIdValue = User.FindFirstValue("userId") ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(userIdValue, out var userId))
        {
            return Unauthorized(new ErrorResponse("Token gecersiz."));
        }

        var user = await authService.GetCurrentUserAsync(userId, cancellationToken);
        if (user is null)
        {
            return Unauthorized(new ErrorResponse("Kullanici bulunamadi veya pasif durumda."));
        }

        return Ok(user);
    }
}

public sealed record LoginRequest(string Email, string Password);

public sealed record LoginResponse(string Token, AuthUserDto User);

public sealed record ErrorResponse(string Message);
