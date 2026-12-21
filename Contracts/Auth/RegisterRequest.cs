using System.ComponentModel.DataAnnotations;

namespace Tazkarti.Api.Contracts.Auth;

/// <summary>Credentials and profile details for creating a client account.</summary>
public sealed record RegisterRequest
{
    [Required, StringLength(100, MinimumLength = 2)]
    public required string DisplayName { get; init; }

    [Required, EmailAddress, StringLength(256)]
    public required string Email { get; init; }

    [Required, MinLength(8), StringLength(100)]
    public required string Password { get; init; }
}