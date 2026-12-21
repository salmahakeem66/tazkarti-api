using Tazkarti.Api.Contracts.Auth;

namespace Tazkarti.Api.Services;

public interface IAuthService
{
    Task<AuthOperationResult> RegisterAsync(RegisterRequest request);
    Task<AuthOperationResult> LoginAsync(LoginRequest request);
}