namespace Tazkarti.Api.Contracts.Auth;

/// <summary>Authentication token and basic account details returned after sign-in.</summary>
public sealed record AuthResponse(
    string AccessToken,
    DateTimeOffset ExpiresAt,
    string Email,
    string DisplayName,
    IReadOnlyList<string> Roles);