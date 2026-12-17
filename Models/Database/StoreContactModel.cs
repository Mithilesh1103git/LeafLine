using System.ComponentModel.DataAnnotations;

namespace LeafLine.Models.Database;

/// <summary>
/// The store's contact details shown on the Contact Us page. There is one row, with Id 1.
/// Administrators change it from the admin dashboard.
/// </summary>
public class StoreContact
{
    public const int SingletonId = 1;

    public int Id { get; set; } = SingletonId;

    [Required, StringLength(200)]
    public string SupportEmail { get; set; } = string.Empty;

    [Required, StringLength(30)]
    public string SupportPhone { get; set; } = string.Empty;

    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    /// <summary>The administrator who last changed the details. Null when seeded.</summary>
    [StringLength(450)]
    public string? UpdatedByUserId { get; set; }
}
