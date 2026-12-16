using System.ComponentModel.DataAnnotations;

namespace MyApp.Api.Contracts;

public sealed class RegisterUserRequest
{
    [Required]
    [StringLength(30, MinimumLength = 3)]
    public string FirstName { get; set; } = string.Empty;

    [Required]
    [StringLength(30, MinimumLength = 3)]
    public string LastName { get; set; } = string.Empty;

    [Phone]
    [StringLength(32)]
    public string? PhoneNumber { get; set; }

    [Required]
    [EmailAddress]
    [StringLength(254)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [DataType(DataType.Password)]
    [StringLength(24, MinimumLength = 12)]
    [RegularExpression("^(?=.*[a-z])(?=.*[A-Z])(?=.*\\d)(?=.*[^A-Za-z0-9]).{12,24}$", ErrorMessage = "Password must be at least 12 characters and include an uppercase letter, a lowercase letter, a number, and a symbol.")]
    public string Password { get; set; } = string.Empty;
}
