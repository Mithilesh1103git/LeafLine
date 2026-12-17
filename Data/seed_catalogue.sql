-- LeafLine catalogue seed data (PostgreSQL)
--
-- The app loads the same data at startup (Data/CatalogueSeeder.cs), so this file is optional.
-- Use it only to load the data by hand. Run it AFTER the EF migrations have created the tables:
--   psql -h <host> -U <user> -d <database> -f Data/seed_catalogue.sql
--
-- What it adds:
--   * 25 plants and 10 pots/supplies (the PRD minimum), in USD
--   * 6 plant delivery cities (the app also seeds these at startup; duplicates are skipped)
--
-- Enum values stored as integers (matching the EF model):
--   Products.Type:               0 = Plant, 1 = Pot, 2 = Supply
--   Products.LightRequirement:   0 = Low, 1 = Medium, 2 = Bright   (plants only)
--   Products.GrowingEnvironment: 0 = Indoor, 1 = Outdoor           (plants only)
--
-- Safe to re-run: rows use fixed ids and "ON CONFLICT DO NOTHING", so existing rows are left unchanged.
-- Pet-safety values are placeholders for the demo. Check them against the ASPCA toxic plant list before publishing.
-- ImageUrl is left empty; the product pages show a placeholder until images are added.

BEGIN;

-- ---------------------------------------------------------------------------
-- Delivery cities (plants can only be delivered to these)
-- ---------------------------------------------------------------------------
INSERT INTO "DeliveryCities" ("Id", "Name", "IsActive", "CreatedAtUtc") VALUES
    ('20000000-0000-4000-8000-000000000001', 'Bengaluru', true, now()),
    ('20000000-0000-4000-8000-000000000002', 'Chennai',   true, now()),
    ('20000000-0000-4000-8000-000000000003', 'Delhi',     true, now()),
    ('20000000-0000-4000-8000-000000000004', 'Hyderabad', true, now()),
    ('20000000-0000-4000-8000-000000000005', 'Mumbai',    true, now()),
    ('20000000-0000-4000-8000-000000000006', 'Pune',      true, now())
ON CONFLICT DO NOTHING;

-- ---------------------------------------------------------------------------
-- Plants (Type = 0). Plant-only columns are filled in for every plant.
-- Columns: Id, Name, Type, Description, Price, CurrencyCode, ImageUrl, StockQuantity,
--          LightRequirement, WateringGuidance, IsPetSafe, GrowingEnvironment, PlantSize,
--          IsActive, CreatedAtUtc
-- ---------------------------------------------------------------------------
INSERT INTO "Products" (
    "Id", "Name", "Type", "Description", "Price", "CurrencyCode", "ImageUrl", "StockQuantity",
    "LightRequirement", "WateringGuidance", "IsPetSafe", "GrowingEnvironment", "PlantSize",
    "IsActive", "CreatedAtUtc"
) VALUES
    ('10000000-0000-4000-8000-000000000001', 'Golden Pothos', 0,
     'A trailing vine with heart-shaped leaves. Very forgiving, ideal for beginners.',
     4.99, 'USD', NULL, 40, 0, 'Let the top 2 cm of soil dry out between waterings.', false, 0, 'Medium (15-20 cm pot)', true, now()),

    ('10000000-0000-4000-8000-000000000002', 'Snake Plant Laurentii', 0,
     'Upright sword-shaped leaves with gold edges. Tolerates low light and missed waterings.',
     6.99, 'USD', NULL, 25, 0, 'Water every 2-3 weeks; let the soil dry out fully.', false, 0, 'Medium (20 cm pot)', true, now()),

    ('10000000-0000-4000-8000-000000000003', 'ZZ Plant', 0,
     'Glossy, dark green leaves on upright stems. Very low maintenance.',
     8.99, 'USD', NULL, 15, 0, 'Water every 2-3 weeks. Tolerates neglect.', false, 0, 'Medium (20 cm pot)', true, now()),

    ('10000000-0000-4000-8000-000000000004', 'Peace Lily', 0,
     'White spathes and dark leaves. Blooms in indirect light and shows clearly when thirsty.',
     7.99, 'USD', NULL, 18, 1, 'Water weekly; it droops when it needs water.', false, 0, 'Medium (18 cm pot)', true, now()),

    ('10000000-0000-4000-8000-000000000005', 'Parlor Palm', 0,
     'A compact palm that handles dim corners and stays small indoors.',
     11.99, 'USD', NULL, 10, 0, 'Keep the soil lightly moist; never soggy.', true, 0, 'Medium (20 cm pot)', true, now()),

    ('10000000-0000-4000-8000-000000000006', 'Cast Iron Plant', 0,
     'Nearly indestructible with broad, dark leaves. Suits dark rooms and offices.',
     9.99, 'USD', NULL, 12, 0, 'Water every 1-2 weeks when the topsoil is dry.', true, 0, 'Medium (20 cm pot)', true, now()),

    ('10000000-0000-4000-8000-000000000007', 'Bird''s Nest Fern', 0,
     'Wavy, glossy fronds in a rosette. Grows well in shade.',
     7.99, 'USD', NULL, 14, 0, 'Keep the soil evenly moist; mist the leaves now and then.', true, 0, 'Medium (18 cm pot)', true, now()),

    ('10000000-0000-4000-8000-000000000008', 'Spider Plant', 0,
     'Arching leaves with plantlets. Easy and quick to grow.',
     3.99, 'USD', NULL, 60, 1, 'Water when the top layer of soil feels dry.', true, 0, 'Small (12 cm pot)', true, now()),

    ('10000000-0000-4000-8000-000000000009', 'Boston Fern', 0,
     'Feathery fronds that love humidity. A classic hanging-basket plant.',
     5.99, 'USD', NULL, 20, 1, 'Keep the soil moist and the air humid.', true, 0, 'Medium (18 cm pot)', true, now()),

    ('10000000-0000-4000-8000-000000000010', 'Calathea Orbifolia', 0,
     'Large silver-striped leaves that fold at night. Needs steady moisture.',
     10.99, 'USD', NULL, 8, 1, 'Use filtered water; keep the soil evenly moist.', true, 0, 'Medium (18 cm pot)', true, now()),

    ('10000000-0000-4000-8000-000000000011', 'Peperomia Red Log', 0,
     'Compact, thick-leaved plant with red stems. Low fuss on a shelf or desk.',
     4.99, 'USD', NULL, 22, 1, 'Water when the top 3 cm of soil is dry.', true, 0, 'Small (12 cm pot)', true, now()),

    ('10000000-0000-4000-8000-000000000012', 'Philodendron Brasil', 0,
     'Heart-shaped leaves with bright yellow-green variegation.',
     5.99, 'USD', NULL, 16, 1, 'Water when the top 2-3 cm of soil is dry.', false, 0, 'Medium (18 cm pot)', true, now()),

    ('10000000-0000-4000-8000-000000000013', 'Areca Palm', 0,
     'A feathery palm that brings a tropical look to bright rooms.',
     16.99, 'USD', NULL, 6, 2, 'Keep the soil moist in the growing season; drain well.', true, 0, 'Large (30 cm pot)', true, now()),

    ('10000000-0000-4000-8000-000000000014', 'Money Tree (Pachira)', 0,
     'A braided trunk and glossy leaves. Said to bring good luck.',
     14.99, 'USD', NULL, 7, 2, 'Water when the top 5 cm of soil is dry.', true, 0, 'Large (25 cm pot)', true, now()),

    ('10000000-0000-4000-8000-000000000015', 'Fiddle Leaf Fig', 0,
     'Large violin-shaped leaves for a bold statement in bright rooms.',
     23.99, 'USD', NULL, 4, 2, 'Water weekly; keep away from cold drafts.', false, 0, 'Large (30 cm pot)', true, now()),

    ('10000000-0000-4000-8000-000000000016', 'Rubber Plant', 0,
     'Thick, glossy leaves on a sturdy stem. Grows tall in bright light.',
     12.99, 'USD', NULL, 9, 2, 'Water when the top 2-3 cm of soil is dry.', false, 0, 'Large (25 cm pot)', true, now()),

    ('10000000-0000-4000-8000-000000000017', 'Aloe Vera', 0,
     'Succulent with healing gel in its leaves. Needs sun and little water.',
     2.99, 'USD', NULL, 45, 2, 'Water deeply every 2-3 weeks; let the soil dry out.', false, 0, 'Small (12 cm pot)', true, now()),

    ('10000000-0000-4000-8000-000000000018', 'Jade Plant', 0,
     'Chubby leaves on woody stems. Lucky plant that lives for years.',
     3.99, 'USD', NULL, 30, 2, 'Water every 2-3 weeks; let the soil dry completely.', false, 0, 'Small (12 cm pot)', true, now()),

    ('10000000-0000-4000-8000-000000000019', 'Zebra Haworthia', 0,
     'A small succulent with white-striped rosettes. Good for desks and windowsills.',
     3.99, 'USD', NULL, 35, 2, 'Water every 2-3 weeks; avoid water on the rosette.', true, 0, 'Small (10 cm pot)', true, now()),

    ('10000000-0000-4000-8000-000000000020', 'Ponytail Palm', 0,
     'A swollen trunk with long, arching leaves. Very drought tolerant.',
     18.99, 'USD', NULL, 5, 2, 'Water every 2-3 weeks; it stores water in its trunk.', true, 0, 'Medium (20 cm pot)', true, now()),

    ('10000000-0000-4000-8000-000000000021', 'English Lavender', 0,
     'Fragrant purple flowers and silver foliage. Loves sun and sharp drainage.',
     4.99, 'USD', NULL, 26, 2, 'Water when the soil is dry; needs good drainage.', false, 1, 'Medium (15 cm pot)', true, now()),

    ('10000000-0000-4000-8000-000000000022', 'Rosemary', 0,
     'Aromatic herb for the kitchen or balcony. Water sparingly.',
     2.99, 'USD', NULL, 30, 2, 'Water when the top 2 cm of soil is dry.', true, 1, 'Medium (15 cm pot)', true, now()),

    ('10000000-0000-4000-8000-000000000023', 'Mint', 0,
     'Fresh, fast-growing herb. Keep it in its own pot so it does not spread.',
     2.99, 'USD', NULL, 50, 1, 'Keep the soil consistently moist.', false, 1, 'Small (12 cm pot)', true, now()),

    ('10000000-0000-4000-8000-000000000024', 'Bougainvillea', 0,
     'Papery bracts in pink, purple, or orange. Flowers best in full sun.',
     5.99, 'USD', NULL, 12, 2, 'Water deeply; water less in winter.', true, 1, 'Medium (20 cm pot)', true, now()),

    ('10000000-0000-4000-8000-000000000025', 'Hibiscus', 0,
     'Large, colourful flowers through the warm months. Full sun, regular watering.',
     5.99, 'USD', NULL, 10, 2, 'Water daily in summer; keep the soil moist, not soggy.', true, 1, 'Medium (20 cm pot)', true, now())
ON CONFLICT DO NOTHING;

-- ---------------------------------------------------------------------------
-- Pots and supplies (Type = 1 for pots, 2 for supplies).
-- Plant-only columns are NULL, as the model requires. These can be delivered anywhere.
-- ---------------------------------------------------------------------------
INSERT INTO "Products" (
    "Id", "Name", "Type", "Description", "Price", "CurrencyCode", "ImageUrl", "StockQuantity",
    "LightRequirement", "WateringGuidance", "IsPetSafe", "GrowingEnvironment", "PlantSize",
    "IsActive", "CreatedAtUtc"
) VALUES
    ('10000000-0000-4000-8000-000000000026', 'Terracotta Pot 15 cm', 1,
     'Classic unglazed clay pot with a drainage hole. Breathable for roots.',
     2.99, 'USD', NULL, 80, NULL, NULL, NULL, NULL, NULL, true, now()),

    ('10000000-0000-4000-8000-000000000027', 'Terracotta Pot 25 cm', 1,
     'Larger unglazed clay pot for shrubs and bigger palms.',
     4.99, 'USD', NULL, 50, NULL, NULL, NULL, NULL, NULL, true, now()),

    ('10000000-0000-4000-8000-000000000028', 'Glazed Ceramic Planter, Sage 20 cm', 1,
     'Matte sage-green glazed planter with a drainage hole and saucer.',
     7.99, 'USD', NULL, 20, NULL, NULL, NULL, NULL, NULL, true, now()),

    ('10000000-0000-4000-8000-000000000029', 'Self-Watering Planter 30 cm', 1,
     'Reservoir planter that waters from below. Good for busy weeks.',
     11.99, 'USD', NULL, 12, NULL, NULL, NULL, NULL, NULL, true, now()),

    ('10000000-0000-4000-8000-000000000030', 'Macrame Hanging Planter', 1,
     'Cotton hanger for trailing plants such as pothos or string of pearls.',
     3.99, 'USD', NULL, 25, NULL, NULL, NULL, NULL, NULL, true, now()),

    ('10000000-0000-4000-8000-000000000031', 'All-Purpose Potting Mix 5 L', 2,
     'Peat-free blend with perlite for good drainage. Suits most houseplants.',
     3.99, 'USD', NULL, 60, NULL, NULL, NULL, NULL, NULL, true, now()),

    ('10000000-0000-4000-8000-000000000032', 'Cactus and Succulent Mix 2 L', 2,
     'Gritty mix that drains quickly. Ideal for aloe, jade, and haworthia.',
     2.99, 'USD', NULL, 40, NULL, NULL, NULL, NULL, NULL, true, now()),

    ('10000000-0000-4000-8000-000000000033', 'Slow-Release Plant Fertiliser 500 g', 2,
     'Feeds plants for up to three months. Use during the growing season.',
     4.99, 'USD', NULL, 30, NULL, NULL, NULL, NULL, NULL, true, now()),

    ('10000000-0000-4000-8000-000000000034', 'Ceramic Watering Can 1 L', 2,
     'Narrow spout for precise watering of small pots.',
     5.99, 'USD', NULL, 15, NULL, NULL, NULL, NULL, NULL, true, now()),

    ('10000000-0000-4000-8000-000000000035', 'Stainless Pruning Shears', 2,
     'Sharp, rust-resistant shears for trimming stems and dead leaves.',
     4.99, 'USD', NULL, 18, NULL, NULL, NULL, NULL, NULL, true, now())
ON CONFLICT DO NOTHING;

COMMIT;

-- Check the result (run separately):
--   SELECT "Type", COUNT(*) FROM "Products" GROUP BY "Type" ORDER BY "Type";
--   Expected: Type 0 = 25 plants, Type 1 = 5 pots, Type 2 = 5 supplies.
--   SELECT COUNT(*) FROM "DeliveryCities" WHERE "IsActive";   -- expected: 6
