using LeafLine.Models.Database;
using Microsoft.EntityFrameworkCore;

namespace LeafLine.Data;

/// <summary>
/// Sample catalogue: 25 plants and 10 pots and supplies (the PRD minimum), priced in USD.
/// Runs at startup after migrations. Products are matched by fixed id, so existing rows are left unchanged
/// and running the seeder again adds nothing.
/// </summary>
public static class CatalogueSeeder
{
    public static async Task SeedProductsAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();

        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var samples = SampleProducts();

        // Add products that are not in the database yet.
        var existing = await db.Products.ToListAsync();
        var existingIds = existing.Select(p => p.Id).ToHashSet();
        var missing = samples.Where(s => !existingIds.Contains(s.Id)).ToList();
        if (missing.Count > 0)
            db.Products.AddRange(missing);

        // Fill in images for products that were seeded before images were added. Existing images are not changed.
        foreach (var product in existing)
        {
            var sample = samples.FirstOrDefault(s => s.Id == product.Id);
            if (sample?.ImageUrl is not null && string.IsNullOrEmpty(product.ImageUrl))
                product.ImageUrl = sample.ImageUrl;
        }

        if (missing.Count > 0 || db.ChangeTracker.HasChanges())
            await db.SaveChangesAsync();
    }

    // Photos are in wwwroot/images/products, named by product id. See CREDITS.md there for licences and authors.
    private static string ImagePath(int number) => $"/images/products/{number}.jpg";

    private static List<Product> SampleProducts() =>
    [
        // ---- Plants ----
        Plant(1, "Golden Pothos",
            "A trailing vine with heart-shaped leaves. Very forgiving, ideal for beginners.",
            4.99m, 40, LightRequirement.Low, "Let the top 2 cm of soil dry out between waterings.",
            petSafe: false, GrowingEnvironment.Indoor, "Medium (15-20 cm pot)"),

        Plant(2, "Snake Plant Laurentii",
            "Upright sword-shaped leaves with gold edges. Tolerates low light and missed waterings.",
            6.99m, 25, LightRequirement.Low, "Water every 2-3 weeks; let the soil dry out fully.",
            petSafe: false, GrowingEnvironment.Indoor, "Medium (20 cm pot)"),

        Plant(3, "ZZ Plant",
            "Glossy, dark green leaves on upright stems. Very low maintenance.",
            8.99m, 15, LightRequirement.Low, "Water every 2-3 weeks. Tolerates neglect.",
            petSafe: false, GrowingEnvironment.Indoor, "Medium (20 cm pot)"),

        Plant(4, "Peace Lily",
            "White spathes and dark leaves. Blooms in indirect light and shows clearly when thirsty.",
            7.99m, 18, LightRequirement.Medium, "Water weekly; it droops when it needs water.",
            petSafe: false, GrowingEnvironment.Indoor, "Medium (18 cm pot)"),

        Plant(5, "Parlor Palm",
            "A compact palm that handles dim corners and stays small indoors.",
            11.99m, 10, LightRequirement.Low, "Keep the soil lightly moist; never soggy.",
            petSafe: true, GrowingEnvironment.Indoor, "Medium (20 cm pot)"),

        Plant(6, "Cast Iron Plant",
            "Nearly indestructible with broad, dark leaves. Suits dark rooms and offices.",
            9.99m, 12, LightRequirement.Low, "Water every 1-2 weeks when the topsoil is dry.",
            petSafe: true, GrowingEnvironment.Indoor, "Medium (20 cm pot)"),

        Plant(7, "Bird's Nest Fern",
            "Wavy, glossy fronds in a rosette. Grows well in shade.",
            7.99m, 14, LightRequirement.Low, "Keep the soil evenly moist; mist the leaves now and then.",
            petSafe: true, GrowingEnvironment.Indoor, "Medium (18 cm pot)"),

        Plant(8, "Spider Plant",
            "Arching leaves with plantlets. Easy and quick to grow.",
            3.99m, 60, LightRequirement.Medium, "Water when the top layer of soil feels dry.",
            petSafe: true, GrowingEnvironment.Indoor, "Small (12 cm pot)"),

        Plant(9, "Boston Fern",
            "Feathery fronds that love humidity. A classic hanging-basket plant.",
            5.99m, 20, LightRequirement.Medium, "Keep the soil moist and the air humid.",
            petSafe: true, GrowingEnvironment.Indoor, "Medium (18 cm pot)"),

        Plant(10, "Calathea Orbifolia",
            "Large silver-striped leaves that fold at night. Needs steady moisture.",
            10.99m, 8, LightRequirement.Medium, "Use filtered water; keep the soil evenly moist.",
            petSafe: true, GrowingEnvironment.Indoor, "Medium (18 cm pot)"),

        Plant(11, "Peperomia Red Log",
            "Compact, thick-leaved plant with red stems. Low fuss on a shelf or desk.",
            4.99m, 22, LightRequirement.Medium, "Water when the top 3 cm of soil is dry.",
            petSafe: true, GrowingEnvironment.Indoor, "Small (12 cm pot)"),

        Plant(12, "Philodendron Brasil",
            "Heart-shaped leaves with bright yellow-green variegation.",
            5.99m, 16, LightRequirement.Medium, "Water when the top 2-3 cm of soil is dry.",
            petSafe: false, GrowingEnvironment.Indoor, "Medium (18 cm pot)"),

        Plant(13, "Areca Palm",
            "A feathery palm that brings a tropical look to bright rooms.",
            16.99m, 6, LightRequirement.Bright, "Keep the soil moist in the growing season; drain well.",
            petSafe: true, GrowingEnvironment.Indoor, "Large (30 cm pot)"),

        Plant(14, "Money Tree (Pachira)",
            "A braided trunk and glossy leaves. Said to bring good luck.",
            14.99m, 7, LightRequirement.Bright, "Water when the top 5 cm of soil is dry.",
            petSafe: true, GrowingEnvironment.Indoor, "Large (25 cm pot)"),

        Plant(15, "Fiddle Leaf Fig",
            "Large violin-shaped leaves for a bold statement in bright rooms.",
            23.99m, 4, LightRequirement.Bright, "Water weekly; keep away from cold drafts.",
            petSafe: false, GrowingEnvironment.Indoor, "Large (30 cm pot)"),

        Plant(16, "Rubber Plant",
            "Thick, glossy leaves on a sturdy stem. Grows tall in bright light.",
            12.99m, 9, LightRequirement.Bright, "Water when the top 2-3 cm of soil is dry.",
            petSafe: false, GrowingEnvironment.Indoor, "Large (25 cm pot)"),

        Plant(17, "Aloe Vera",
            "Succulent with healing gel in its leaves. Needs sun and little water.",
            2.99m, 45, LightRequirement.Bright, "Water deeply every 2-3 weeks; let the soil dry out.",
            petSafe: false, GrowingEnvironment.Indoor, "Small (12 cm pot)"),

        Plant(18, "Jade Plant",
            "Chubby leaves on woody stems. Lucky plant that lives for years.",
            3.99m, 30, LightRequirement.Bright, "Water every 2-3 weeks; let the soil dry completely.",
            petSafe: false, GrowingEnvironment.Indoor, "Small (12 cm pot)"),

        Plant(19, "Zebra Haworthia",
            "A small succulent with white-striped rosettes. Good for desks and windowsills.",
            3.99m, 35, LightRequirement.Bright, "Water every 2-3 weeks; avoid water on the rosette.",
            petSafe: true, GrowingEnvironment.Indoor, "Small (10 cm pot)"),

        Plant(20, "Ponytail Palm",
            "A swollen trunk with long, arching leaves. Very drought tolerant.",
            18.99m, 5, LightRequirement.Bright, "Water every 2-3 weeks; it stores water in its trunk.",
            petSafe: true, GrowingEnvironment.Indoor, "Medium (20 cm pot)"),

        Plant(21, "English Lavender",
            "Fragrant purple flowers and silver foliage. Loves sun and sharp drainage.",
            4.99m, 26, LightRequirement.Bright, "Water when the soil is dry; needs good drainage.",
            petSafe: false, GrowingEnvironment.Outdoor, "Medium (15 cm pot)"),

        Plant(22, "Rosemary",
            "Aromatic herb for the kitchen or balcony. Water sparingly.",
            2.99m, 30, LightRequirement.Bright, "Water when the top 2 cm of soil is dry.",
            petSafe: true, GrowingEnvironment.Outdoor, "Medium (15 cm pot)"),

        Plant(23, "Mint",
            "Fresh, fast-growing herb. Keep it in its own pot so it does not spread.",
            2.99m, 50, LightRequirement.Medium, "Keep the soil consistently moist.",
            petSafe: false, GrowingEnvironment.Outdoor, "Small (12 cm pot)"),

        Plant(24, "Bougainvillea",
            "Papery bracts in pink, purple, or orange. Flowers best in full sun.",
            5.99m, 12, LightRequirement.Bright, "Water deeply; water less in winter.",
            petSafe: true, GrowingEnvironment.Outdoor, "Medium (20 cm pot)"),

        Plant(25, "Hibiscus",
            "Large, colourful flowers through the warm months. Full sun, regular watering.",
            5.99m, 10, LightRequirement.Bright, "Water daily in summer; keep the soil moist, not soggy.",
            petSafe: true, GrowingEnvironment.Outdoor, "Medium (20 cm pot)"),

        // ---- Pots (delivered anywhere; plant-only fields stay empty) ----
        Other(26, "Terracotta Pot 15 cm", ProductType.Pot,
            "Classic unglazed clay pot with a drainage hole. Breathable for roots.", 2.99m, 80),

        Other(27, "Terracotta Pot 25 cm", ProductType.Pot,
            "Larger unglazed clay pot for shrubs and bigger palms.", 4.99m, 50),

        Other(28, "Glazed Ceramic Planter, Sage 20 cm", ProductType.Pot,
            "Matte sage-green glazed planter with a drainage hole and saucer.", 7.99m, 20),

        Other(29, "Self-Watering Planter 30 cm", ProductType.Pot,
            "Reservoir planter that waters from below. Good for busy weeks.", 11.99m, 12),

        Other(30, "Macrame Hanging Planter", ProductType.Pot,
            "Cotton hanger for trailing plants such as pothos or string of pearls.", 3.99m, 25),

        // ---- Supplies ----
        Other(31, "All-Purpose Potting Mix 5 L", ProductType.Supply,
            "Peat-free blend with perlite for good drainage. Suits most houseplants.", 3.99m, 60),

        Other(32, "Cactus and Succulent Mix 2 L", ProductType.Supply,
            "Gritty mix that drains quickly. Ideal for aloe, jade, and haworthia.", 2.99m, 40),

        Other(33, "Slow-Release Plant Fertiliser 500 g", ProductType.Supply,
            "Feeds plants for up to three months. Use during the growing season.", 4.99m, 30),

        Other(34, "Ceramic Watering Can 1 L", ProductType.Supply,
            "Narrow spout for precise watering of small pots.", 5.99m, 15),

        Other(35, "Stainless Pruning Shears", ProductType.Supply,
            "Sharp, rust-resistant shears for trimming stems and dead leaves.", 4.99m, 18),
    ];

    // Fixed ids in the same format as the original SQL seed, so the rows can be matched on later runs.
    private static Guid Id(int number) => Guid.Parse($"10000000-0000-4000-8000-{number:D12}");

    private static Product Plant(
        int number, string name, string description, decimal price, int stock,
        LightRequirement light, string watering, bool petSafe, GrowingEnvironment environment, string size) =>
        new()
        {
            Id = Id(number),
            Name = name,
            Type = ProductType.Plant,
            Description = description,
            Price = price,
            CurrencyCode = "USD",
            ImageUrl = ImagePath(number),
            StockQuantity = stock,
            LightRequirement = light,
            WateringGuidance = watering,
            IsPetSafe = petSafe,
            GrowingEnvironment = environment,
            PlantSize = size,
            IsActive = true
        };

    private static Product Other(int number, string name, ProductType type, string description, decimal price, int stock) =>
        new()
        {
            Id = Id(number),
            Name = name,
            Type = type,
            Description = description,
            Price = price,
            CurrencyCode = "USD",
            ImageUrl = ImagePath(number),
            StockQuantity = stock,
            IsActive = true
        };
}
