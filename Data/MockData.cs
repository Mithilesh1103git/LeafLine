namespace LeafLine.Data;

/// <summary>
/// View models and sample public landing-page content.
/// Replace this sample source with configuration or a content service as the app grows.
/// </summary>
public sealed class LandingPageViewModel
{
    public string BrandName { get; init; } = string.Empty;
    public string Announcement { get; init; } = string.Empty;
    public string LoginUrl { get; init; } = "/Auth/UserLogin1";
    public string LoginController { get; init; } = "Auth";
    public string LoginAction { get; init; } = "UserLogin";
    public string HeroEyebrow { get; init; } = string.Empty;
    public string HeroTitle { get; init; } = string.Empty;
    public string HeroDescription { get; init; } = string.Empty;
    public string HeroImageUrl { get; init; } = string.Empty;
    public string HeroImageAlt { get; init; } = string.Empty;
    public string PrimaryActionText { get; init; } = string.Empty;
    public string SecondaryActionText { get; init; } = string.Empty;
    public string FeaturesEyebrow { get; init; } = string.Empty;
    public string FeaturesTitle { get; init; } = string.Empty;
    public string FeaturesDescription { get; init; } = string.Empty;
    public string PreviewEyebrow { get; init; } = string.Empty;
    public string PreviewTitle { get; init; } = string.Empty;
    public string PreviewDescription { get; init; } = string.Empty;
    public string DeliveryTitle { get; init; } = string.Empty;
    public string DeliveryDescription { get; init; } = string.Empty;
    public string AdminTitle { get; init; } = string.Empty;
    public string AdminDescription { get; init; } = string.Empty;
    public string FooterDescription { get; init; } = string.Empty;
    public IReadOnlyList<NavigationLink> Navigation { get; init; } = [];
    public IReadOnlyList<FeatureCard> Features { get; init; } = [];
    public IReadOnlyList<PreviewDetail> PreviewDetails { get; init; } = [];
    public IReadOnlyList<FooterLink> FooterLinks { get; init; } = [];
}

public sealed record NavigationLink(string Label, string Controller, string Action);
public sealed record FeatureCard(string Number, string Title, string Description, string Icon, string Controller, string Action);
public sealed record PreviewDetail(string Label, string Value, string Icon);
public sealed record FooterLink(string Label, string Controller, string Action);

public static class MockData
{
    public static LandingPageViewModel GetLandingPage() => new()
    {
        BrandName = "LeafLine",
        Announcement = "A calmer way to find and care for your plants",
        LoginUrl = "/Identity/Account/Login",
        HeroEyebrow = "A little more nature, every day",
        HeroTitle = "Bring a little green home.",
        HeroDescription = "Find plants that fit your space, learn what they need, and keep every order in one place.",
        HeroImageUrl = "https://images.unsplash.com/photo-1497250681960-ef046c08a56e?auto=format&fit=crop&w=1800&q=85",
        HeroImageAlt = "Sunlit home filled with leafy houseplants",
        PrimaryActionText = "Sign in to explore",
        SecondaryActionText = "Create your account",
        FeaturesEyebrow = "Everything in one leafy place",
        FeaturesTitle = "A plant store designed around real life",
        FeaturesDescription = "LeafLine brings discovery, care details, checkout, and delivery updates together in one simple experience.",
        PreviewEyebrow = "Know before it comes home",
        PreviewTitle = "The details that help you choose well",
        PreviewDescription = "Every plant page brings its care and suitability information together, so you can choose with confidence.",
        DeliveryTitle = "Delivery that respects where plants can thrive",
        DeliveryDescription = "Plants are available in selected delivery cities. Pots and gardening supplies can be sent anywhere.",
        AdminTitle = "A simpler workspace for the people behind the plants",
        AdminDescription = "Store admins can manage products, review orders, configure plant delivery cities, and update delivery progress.",
        FooterDescription = "Plants, practical care guidance, and a clearer path from choosing to delivery.",
        Navigation =
        [
            new("What’s inside", "Auth", "UserLogin"),
            new("Plant care", "Auth", "UserLogin"),
            new("Delivery", "Auth", "UserLogin")
        ],
        Features =
        [
            new("01", "Find your fit", "Explore plants, pots, and supplies. Filter plants by light, pet safety, indoor or outdoor use, and price.", "⌕", "Auth", "UserLogin"),
            new("02", "Know what it needs", "See light, watering, pet-safety, growing-location, and size details before choosing a plant.", "✳", "Auth", "UserLogin"),
            new("03", "Keep your orders close", "Save your cart, check out securely in the PayPal Sandbox, and see your order and delivery updates.", "↗", "Auth", "UserLogin")
        ],
        PreviewDetails =
        [
            new("Light", "Low · Medium · Bright", "☼"),
            new("Watering", "Practical care guidance", "◌"),
            new("Pet safety", "Clearly shown", "♡"),
            new("Growing space", "Indoor or outdoor", "⌂")
        ],
        FooterLinks =
        [
            new("Sign in", "Auth", "UserLogin"),
            new("Create account", "Auth", "UserLogin"),
            new("Open LeafLine", "Auth", "UserLogin"),
        ]
    };
}
