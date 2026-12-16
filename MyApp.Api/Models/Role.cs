using System.ComponentModel.DataAnnotations;

namespace MyApp.Api.Models;

public class Role
{
    [Key]
    public Guid RoleId { get; set; } = Guid.NewGuid();

    [Required]
    [StringLength(30, MinimumLength = 3)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [StringLength(30, MinimumLength = 3)]
    public string NormalizedName { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Description { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset? UpdatedAtUtc { get; set; }

    public ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();
}
