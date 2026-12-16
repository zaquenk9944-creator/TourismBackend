using System.ComponentModel.DataAnnotations;

namespace MyApp.Api.Contracts;

public sealed class LoginRequest
{
    [Required]
    [EmailAddress]
    [StringLength(254)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [DataType(DataType.Password)]
    [StringLength(128, MinimumLength = 1)]
    public string Password { get; set; } = string.Empty;
}
