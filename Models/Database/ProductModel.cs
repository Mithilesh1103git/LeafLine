using System.ComponentModel.DataAnnotations;

namespace LeafLine.Models.Database;

public class Product
{
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required, StringLength(160)]
    public string Name { get; set; } = string.Empty;

    [Required]
    public ProductType Type { get; set; }

    [StringLength(2000)]
    public string? Description { get; set; }

    [Range(0.01, 999999.99)]
    public decimal Price { get; set; }

    [Required, StringLength(3)]
    public string CurrencyCode { get; set; } = "USD";

    [StringLength(1000)]
    public string? ImageUrl { get; set; }

    [Range(0, int.MaxValue)]
    public int StockQuantity { get; set; }

    // Used for plants; these remain null for pots and supplies.
    public LightRequirement? LightRequirement { get; set; }

    [StringLength(300)]
    public string? WateringGuidance { get; set; }

    public bool? IsPetSafe { get; set; }

    public GrowingEnvironment? GrowingEnvironment { get; set; }

    [StringLength(80)]
    public string? PlantSize { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
}

public enum ProductType
{
    Plant,
    Pot,
    Supply
}

public enum LightRequirement
{
    Low,
    Medium,
    Bright
}

public enum GrowingEnvironment
{
    Indoor,
    Outdoor
}