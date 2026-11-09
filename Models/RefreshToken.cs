using System.ComponentModel.DataAnnotations;

namespace AutoCare.Models;

public class RefreshToken
{
    public int Id { get; set; }

    [Required]
    [StringLength(64)]
    public string TokenHash { get; set; } = string.Empty;

    [Required]
    public string UserId { get; set; } = string.Empty;

    public ApplicationUser User { get; set; } = null!;

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset ExpiresAt { get; set; }

    public DateTimeOffset? RevokedAt { get; set; }

    [StringLength(64)]
    public string? ReplacedByTokenHash { get; set; }
}