namespace Tazkarti.Api.Contracts.Auth;

/// <summary>Internal result used to map authentication outcomes to HTTP responses.</summary>
public sealed record AuthOperationResult(
    AuthResponse? Response,
    IReadOnlyList<string> Errors,
    bool IsConflict = false);