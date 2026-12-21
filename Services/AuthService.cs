using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using Tazkarti.Api.Contracts.Auth;
using Tazkarti.Api.Models;

namespace Tazkarti.Api.Services;

public sealed class AuthService : IAuthService
{
    private readonly UserManager<AppUser> _userManager;
    private readonly SignInManager<AppUser> _signInManager;
    private readonly IConfiguration _configuration;

    public AuthService(
        UserManager<AppUser> userManager,
        SignInManager<AppUser> signInManager,
        IConfiguration configuration)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _configuration = configuration;
    }

    public async Task<AuthOperationResult> RegisterAsync(RegisterRequest request)
    {
        var email = request.Email.Trim();
        if (await _userManager.FindByEmailAsync(email) is not null)
        {
            return new AuthOperationResult(null, ["An account with this email already exists."], true);
        }

        var user = new AppUser
        {
            UserName = email,
            Email = email,
            DisplayName = request.DisplayName.Trim()
        };

        var createResult = await _userManager.CreateAsync(user, request.Password);
        if (!createResult.Succeeded)
        {
            return new AuthOperationResult(
                null,
                createResult.Errors.Select(error => error.Description).ToArray());
        }

        var roleResult = await _userManager.AddToRoleAsync(user, RoleNames.Client);
        if (!roleResult.Succeeded)
        {
            await _userManager.DeleteAsync(user);
            return new AuthOperationResult(
                null,
                ["The account could not be assigned the Client role. Please try again."]);
        }

        return new AuthOperationResult(await CreateAuthResponseAsync(user), []);
    }

    public async Task<AuthOperationResult> LoginAsync(LoginRequest request)
    {
        var user = await _userManager.FindByEmailAsync(request.Email.Trim());
        if (user is null)
        {
            return new AuthOperationResult(null, ["Email or password is incorrect."]);
        }

        var signInResult = await _signInManager.CheckPasswordSignInAsync(
            user,
            request.Password,
            lockoutOnFailure: true);

        if (!signInResult.Succeeded)
        {
            return new AuthOperationResult(null, ["Email or password is incorrect."]);
        }

        return new AuthOperationResult(await CreateAuthResponseAsync(user), []);
    }

    private async Task<AuthResponse> CreateAuthResponseAsync(AppUser user)
    {
        var signingKeyValue = _configuration["Jwt:SigningKey"]
            ?? throw new InvalidOperationException("JWT signing key is not configured.");
        var issuer = _configuration["Jwt:Issuer"] ?? "Tazkarti.Api";
        var audience = _configuration["Jwt:Audience"] ?? "Tazkarti.Web";
        var expiresAt = DateTimeOffset.UtcNow.AddMinutes(60);
        var roles = await _userManager.GetRolesAsync(user);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id),
            new(JwtRegisteredClaimNames.Email, user.Email ?? string.Empty),
            new(ClaimTypes.NameIdentifier, user.Id),
            new(ClaimTypes.Name, user.DisplayName)
        };
        claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));

        var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKeyValue));
        var credentials = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer,
            audience,
            claims,
            expires: expiresAt.UtcDateTime,
            signingCredentials: credentials);

        return new AuthResponse(
            new JwtSecurityTokenHandler().WriteToken(token),
            expiresAt,
            user.Email ?? string.Empty,
            user.DisplayName,
            roles.ToArray());
    }
}