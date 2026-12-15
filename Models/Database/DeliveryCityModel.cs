using System.ComponentModel.DataAnnotations;

namespace LeafLine.Models.Database;

/// <summary>A city where plants can be delivered. Pots and supplies can be delivered anywhere.</summary>
public class DeliveryCity
{
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required, StringLength(100)]
    public string Name { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}
