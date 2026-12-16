using System.ComponentModel.DataAnnotations;

namespace LeafLine.Models.Database;

/// <summary>One persistent cart per shopper.</summary>
public class Cart
{
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    public string UserId { get; set; } = string.Empty;

    public ApplicationUser User { get; set; } = null!;

    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public ICollection<CartItem> Items { get; set; } = new List<CartItem>();
}

public class CartItem
{
    // No initializer: a default key makes EF insert new items added through Cart.Items.
    // A pre-assigned key makes EF treat the item as existing and issue an UPDATE that matches no row.
    public Guid Id { get; set; }

    public Guid CartId { get; set; }
    public Cart Cart { get; set; } = null!;

    public Guid ProductId { get; set; }
    public Product Product { get; set; } = null!;

    [Range(1, 99)]
    public int Quantity { get; set; }
}
