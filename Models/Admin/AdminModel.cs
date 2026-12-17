using System.ComponentModel.DataAnnotations;
using LeafLine.Models.Database;

namespace LeafLine.Models;

public sealed class AdminDashboardViewModel
{
    public int TotalProducts { get; init; }
    public int ActiveProducts { get; init; }
    public int PlantCount { get; init; }
    public int LowStockCount { get; init; }
    public int NeedsReviewCount { get; init; }
}

/// <summary>Filters for the admin order list. Values are validated on the server.</summary>
public sealed class AdminOrderFilter
{
    [StringLength(100, ErrorMessage = "Search must be 100 characters or fewer.")]
    public string? Search { get; set; }

    public OrderStatus? Status { get; set; }
}

public sealed class AdminOrderListViewModel
{
    public AdminOrderFilter Filter { get; init; } = new();
    public IReadOnlyList<Order> Orders { get; init; } = [];
}

public sealed class AdminOrderDetailViewModel
{
    public Order Order { get; init; } = null!;
    public IReadOnlyList<OrderStatus> NextOrderStatuses { get; init; } = [];

    /// <summary>The current delivery status plus every status it may move to.</summary>
    public IReadOnlyList<DeliveryStatus> DeliveryStatusOptions { get; init; } = [];
    public IReadOnlyList<OrderStatusChange> History { get; init; } = [];
}

/// <summary>The support contact details the admin can change. Shown on the public Contact Us page.</summary>
public sealed class AdminContactViewModel
{
    [Required(ErrorMessage = "Enter a support email address.")]
    [EmailAddress(ErrorMessage = "Enter a valid email address.")]
    [StringLength(200, ErrorMessage = "Email must be 200 characters or fewer.")]
    [Display(Name = "Support email")]
    public string SupportEmail { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter a support phone number.")]
    [RegularExpression(@"^\+?[0-9 ()\-]{7,20}$", ErrorMessage = "Enter a phone number with 7 to 20 digits. You can use +, spaces, brackets, and dashes.")]
    [Display(Name = "Support phone")]
    public string SupportPhone { get; set; } = string.Empty;
}

public sealed class AdminCitiesViewModel
{
    public IReadOnlyList<DeliveryCity> Cities { get; init; } = [];
}

public sealed class AdminProductListViewModel
{
    public AdminProductFilter Filter { get; init; } = new();
    public IReadOnlyList<Product> Products { get; init; } = [];
}

/// <summary>Filters for the admin product list. Values are validated on the server.</summary>
public sealed class AdminProductFilter
{
    [StringLength(100, ErrorMessage = "Search must be 100 characters or fewer.")]
    public string? Search { get; set; }

    public ProductType? Type { get; set; }
}

/// <summary>Create and edit form for plants, pots, and supplies.</summary>
public sealed class ProductFormModel : IValidatableObject
{
    public Guid? Id { get; set; }

    [Required(ErrorMessage = "Enter a product name.")]
    [StringLength(160, ErrorMessage = "Name must be 160 characters or fewer.")]
    [Display(Name = "Name")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Choose a product type.")]
    [Display(Name = "Type")]
    public ProductType Type { get; set; } = ProductType.Plant;

    [StringLength(2000, ErrorMessage = "Description must be 2000 characters or fewer.")]
    [Display(Name = "Description")]
    public string? Description { get; set; }

    [Required(ErrorMessage = "Enter a price.")]
    [Range(0.01, 999999.99, ErrorMessage = "Price must be between 0.01 and 999,999.99.")]
    [Display(Name = "Price")]
    public decimal Price { get; set; }

    [Required(ErrorMessage = "Enter a currency code.")]
    [StringLength(3, MinimumLength = 3, ErrorMessage = "Currency must be a 3-letter code, such as USD.")]
    [Display(Name = "Currency")]
    public string CurrencyCode { get; set; } = "USD";

    [StringLength(1000, ErrorMessage = "Image URL must be 1000 characters or fewer.")]
    [Display(Name = "Image URL")]
    public string? ImageUrl { get; set; }

    [Required(ErrorMessage = "Enter a stock quantity.")]
    [Range(0, int.MaxValue, ErrorMessage = "Stock cannot be negative.")]
    [Display(Name = "Stock quantity")]
    public int StockQuantity { get; set; }

    // Plant-only fields. Required when Type is Plant and ignored otherwise.
    [Display(Name = "Light need")]
    public LightRequirement? Light { get; set; }

    [StringLength(300, ErrorMessage = "Watering guidance must be 300 characters or fewer.")]
    [Display(Name = "Watering guidance")]
    public string? WateringGuidance { get; set; }

    [Display(Name = "Pet safe")]
    public bool? IsPetSafe { get; set; }

    [Display(Name = "Growing space")]
    public GrowingEnvironment? GrowingSpace { get; set; }

    [StringLength(80, ErrorMessage = "Size must be 80 characters or fewer.")]
    [Display(Name = "Size")]
    public string? PlantSize { get; set; }

    [Display(Name = "Active (visible and purchasable)")]
    public bool IsActive { get; set; } = true;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Type != ProductType.Plant)
            yield break;

        if (Light is null)
            yield return new ValidationResult("Choose a light need for this plant.", [nameof(Light)]);

        if (string.IsNullOrWhiteSpace(WateringGuidance))
            yield return new ValidationResult("Enter watering guidance for this plant.", [nameof(WateringGuidance)]);

        if (IsPetSafe is null)
            yield return new ValidationResult("Say whether this plant is pet safe.", [nameof(IsPetSafe)]);

        if (GrowingSpace is null)
            yield return new ValidationResult("Choose indoor or outdoor for this plant.", [nameof(GrowingSpace)]);

        if (string.IsNullOrWhiteSpace(PlantSize))
            yield return new ValidationResult("Enter a size for this plant.", [nameof(PlantSize)]);
    }
}
