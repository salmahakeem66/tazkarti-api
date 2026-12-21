using Microsoft.AspNetCore.Identity;

namespace Tazkarti.Api.Models;

public sealed class AppUser : IdentityUser
{
    public string DisplayName { get; set; } = string.Empty;
}