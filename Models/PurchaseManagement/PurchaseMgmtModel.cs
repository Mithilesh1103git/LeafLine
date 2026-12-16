using System.ComponentModel.DataAnnotations;
using LeafLine.Models.Database;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace LeafLine.Models;

/// <summary>One cart line. Problem is set when the line cannot be ordered as it stands.</summary>
public sealed record CartLine(
    Guid ProductId,
    string Name,
    ProductType Type,
    decimal UnitPrice,
    string CurrencyCode,
    int Quantity,
    int StockQuantity,
    string? Problem)
{
    public decimal LineTotal => UnitPrice * Quantity;
    public bool IsBlocked => Problem is not null;
}

public sealed class CartViewModel
{
    public IReadOnlyList<CartLine> Lines { get; init; } = [];

    public decimal Total => Lines.Sum(l => l.LineTotal);
    public string CurrencyCode => Lines.FirstOrDefault()?.CurrencyCode ?? "USD";
    public bool ContainsPlants => Lines.Any(l => l.Type == ProductType.Plant);
    public bool CanCheckout => Lines.Count > 0 && Lines.All(l => !l.IsBlocked);
}

public sealed class CheckoutViewModel
{
    [Required(ErrorMessage = "Enter the recipient's name.")]
    [StringLength(120, ErrorMessage = "Recipient name must be 120 characters or fewer.")]
    [Display(Name = "Recipient name")]
    public string RecipientName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter the street address.")]
    [StringLength(200, ErrorMessage = "Address must be 200 characters or fewer.")]
    [Display(Name = "Address line 1")]
    public string AddressLine1 { get; set; } = string.Empty;

    [StringLength(200, ErrorMessage = "Address must be 200 characters or fewer.")]
    [Display(Name = "Address line 2")]
    public string? AddressLine2 { get; set; }

    [Required(ErrorMessage = "Enter the city.")]
    [StringLength(100, ErrorMessage = "City must be 100 characters or fewer.")]
    [Display(Name = "City")]
    public string City { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter the postal code.")]
    [StringLength(20, ErrorMessage = "Postal code must be 20 characters or fewer.")]
    [Display(Name = "Postal code")]
    public string PostalCode { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter the country.")]
    [StringLength(100, ErrorMessage = "Country must be 100 characters or fewer.")]
    [Display(Name = "Country")]
    public string Country { get; set; } = "India";

    // Filled in by the server. Never bound from the form.
    [BindNever]
    public CartViewModel Cart { get; set; } = new();

    [BindNever]
    public IReadOnlyList<string> SupportedCities { get; set; } = [];
}
