using System.ComponentModel.DataAnnotations;
using LeafLine.Models.Database;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace LeafLine.Models;

/// <summary>Query-string filters for the shopping catalogue. Every value is validated on the server.</summary>
public sealed class ShoppingFilter
{
    [StringLength(100, ErrorMessage = "Search must be 100 characters or fewer.")]
    [Display(Name = "Search")]
    public string? Search { get; set; }

    [Display(Name = "Type")]
    public ProductType? Type { get; set; }

    [Display(Name = "Light")]
    public LightRequirement? Light { get; set; }

    [Display(Name = "Pet safe")]
    public bool? PetSafe { get; set; }

    [Display(Name = "Growing space")]
    public GrowingEnvironment? GrowingSpace { get; set; }

    [Range(0, 999999.99, ErrorMessage = "Minimum price must be between 0 and 999,999.99.")]
    [Display(Name = "Min price")]
    public decimal? MinPrice { get; set; }

    [Range(0, 999999.99, ErrorMessage = "Maximum price must be between 0 and 999,999.99.")]
    [Display(Name = "Max price")]
    public decimal? MaxPrice { get; set; }

    [RegularExpression("^(name|price-asc|price-desc)$", ErrorMessage = "Choose a valid sort order.")]
    [Display(Name = "Sort by")]
    public string? Sort { get; set; } = "name";
}

/// <summary>A single product as shown on the shopping page.</summary>
public sealed record ProductCard(
    Guid Id,
    string Name,
    ProductType Type,
    string? Description,
    decimal Price,
    string CurrencyCode,
    string? ImageUrl,
    int StockQuantity,
    LightRequirement? Light,
    bool? IsPetSafe,
    GrowingEnvironment? GrowingSpace,
    string? PlantSize,
    string? WateringGuidance);

/// <summary>Full product page: care details, stock, and the cities plants can be delivered to.</summary>
public sealed class ProductDetailViewModel
{
    public Product Product { get; init; } = null!;
    public IReadOnlyList<string> SupportedCities { get; init; } = [];
    public int QuantityInCart { get; init; }
}

public sealed class ShoppingViewModel
{
    public ShoppingFilter Filter { get; init; } = new();
    public IReadOnlyList<ProductCard> Products { get; init; } = [];

    /// <summary>Quantity of each product already in the signed-in shopper's cart. Empty when no one is signed in.</summary>
    public IReadOnlyDictionary<Guid, int> CartQuantities { get; init; } = new Dictionary<Guid, int>();

    /// <summary>Builds a select list whose first entry means "no filter".</summary>
    public static IEnumerable<SelectListItem> EnumOptions<T>(string anyLabel) where T : struct, Enum
    {
        yield return new SelectListItem(anyLabel, string.Empty);
        foreach (var value in Enum.GetValues<T>())
            yield return new SelectListItem(value.ToString(), value.ToString());
    }

    public static IEnumerable<SelectListItem> BoolOptions(string anyLabel)
    {
        yield return new SelectListItem(anyLabel, string.Empty);
        yield return new SelectListItem("Yes", "true");
        yield return new SelectListItem("No", "false");
    }

    public static IEnumerable<SelectListItem> SortOptions()
    {
        yield return new SelectListItem("Name (A–Z)", "name");
        yield return new SelectListItem("Price (low to high)", "price-asc");
        yield return new SelectListItem("Price (high to low)", "price-desc");
    }
}
