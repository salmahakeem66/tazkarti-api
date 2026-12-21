using System.ComponentModel.DataAnnotations;

namespace Tazkarti.Api.Contracts.Auth;

/// <summary>Credentials used to authenticate an existing account.</summary>
public sealed record LoginRequest
{
    [Required, EmailAddress, StringLength(256)]
    public required string Email { get; init; }

    [Required, StringLength(100)]
    public required string Password { get; init; }
}