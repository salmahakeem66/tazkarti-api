using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tazkarti.Api.Contracts.Auth;
using Tazkarti.Api.Services;

namespace Tazkarti.Api.Controllers;

/// <summary>Registration, login, and current-account endpoints.</summary>
[ApiController]
[Route("api/auth")]
public sealed class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    /// <summary>Creates a client account and returns a bearer token.</summary>
    [HttpPost("register")]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AuthResponse>> Register(RegisterRequest request)
    {
        var result = await _authService.RegisterAsync(request);
        if (result.IsConflict)
        {
            return Conflict(new ProblemDetails
            {
                Title = "Email already registered",
                Detail = result.Errors.FirstOrDefault()
            });
        }

        if (result.Response is null)
        {
            return BadRequest(new ValidationProblemDetails(
                new Dictionary<string, string[]> { ["account"] = result.Errors.ToArray() }));
        }

        return CreatedAtAction(nameof(Me), null, result.Response);
    }

    /// <summary>Authenticates an account and returns a bearer token.</summary>
    [HttpPost("login")]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request)
    {
        var result = await _authService.LoginAsync(request);
        if (result.Response is null)
        {
            return Unauthorized(new ProblemDetails
            {
                Title = "Sign-in failed",
                Detail = "Email or password is incorrect."
            });
        }

        return Ok(result.Response);
    }

    /// <summary>Returns the authenticated account's basic claims.</summary>
    [Authorize]
    [HttpGet("me")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public ActionResult<object> Me()
    {
        return Ok(new
        {
            Id = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value,
            Email = User.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value
                ?? User.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Email)?.Value,
            DisplayName = User.Identity?.Name,
            Roles = User.FindAll(System.Security.Claims.ClaimTypes.Role).Select(claim => claim.Value)
        });
    }
}