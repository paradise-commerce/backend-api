using Api.Features.Catalog.Entities;
using Api.Features.Categories.Entities;
using Api.Features.Drops.Entities;
using Api.Shared.Domain;
using Bogus;

namespace Api.Shared.Persistence;

public record CatalogSeedResult(
    List<Category> Categories,
    List<Drop> Drops,
    List<Product> Products);

public static class BogusCatalogGenerator
{
    private static readonly (string En, string Uk, string Code, string Hex)[] Palette =
    [
        ("Obsidian Black",  "Чорний обсидіан", "BLK", "#141414"),
        ("Chalk White",     "Крейдяний білий", "WHT", "#F4F4F0"),
        ("Washed Graphite", "Випраний графіт", "GRF", "#3D3F42"),
        ("Sage Green",      "Шавлієвий",       "SGE", "#7D8B74"),
        ("Sand Beige",      "Пісочний беж",    "SND", "#D6C7B2")
    ];

    private static readonly string[] Sizes = ["XS", "S", "M", "L", "XL"];

    public static CatalogSeedResult GenerateCatalog(int productsCount = 20, int dropsCount = 3)
    {
        Randomizer.Seed = new Random(42);

        var fakerEn = new Faker("en");
        var fakerUk = new Faker("uk");

        var categories = GenerateCategories();
        var drops      = GenerateDrops(dropsCount, fakerEn, fakerUk);
        var products   = GenerateProducts(productsCount, categories, drops, fakerEn, fakerUk);

        return new CatalogSeedResult(categories, drops, products);
    }

    private static List<Category> GenerateCategories()
    {
        var items = new (string Slug, string En, string Uk, string ImageUrl, bool ShowOnHome)[]
        {
            ("hoodies",     "Hoodies",     "Худі",       "", false),
            ("t-shirts",    "T-Shirts",    "Футболки",   "", false),
            ("sweatshirts", "Sweatshirts", "Світшоти",   "", false),
            ("pants",       "Pants",       "Штани",      "", false),
            ("accessories", "Accessories", "Аксесуари",  "", false),
            ("man",         "Man",         "Чоловікам",  "https://res.cloudinary.com/la4puo8k/image/upload/v1798025101/category_man.avif", true),
            ("women",       "Women",       "Жінкам",     "https://res.cloudinary.com/la4puo8k/image/upload/v1798025101/category_woman.avif", true),
            ("limited",     "Limited",     "Лімітована", "https://res.cloudinary.com/la4puo8k/image/upload/v1798025101/category_limited.avif", true)
        };

        return items.Select((item, index) => new Category
        {
            Slug = item.Slug,
            Name = new LocalizedText { En = item.En, Uk = item.Uk },
            ImageUrl = item.ImageUrl,
            ShowOnHome = item.ShowOnHome,
            SortOrder = index + 1,
            IsActive = true
        }).ToList();
    }

    private static List<Drop> GenerateDrops(int count, Faker fakerEn, Faker fakerUk)
    {
        var drops = new List<Drop>(count);

        for (var i = 1; i <= count; i++)
        {
            var isLatest = i == count;
            var titleEn = $"DROP {i:D2}: {fakerEn.Commerce.Department().ToUpperInvariant()}";
            var titleUk = $"ДРОП {i:D2}: {fakerUk.Commerce.Department().ToUpperInvariant()}";

            drops.Add(new Drop
            {
                Slug = $"drop-{i:D2}-{fakerEn.Lorem.Slug(2)}",
                Title = new LocalizedText { En = titleEn, Uk = titleUk },
                Description = new LocalizedText
                {
                    En = fakerEn.Lorem.Sentence(10),
                    Uk = fakerUk.Lorem.Sentence(10)
                },
                BannerImageUrl = $"https://res.cloudinary.com/la4puo8k/image/upload/v1797961155/brend_001.png",
                ReleaseDateUtc = DateTime.UtcNow.AddDays(-15 * (count - i)),
                IsActive = isLatest
            });
        }

        return drops;
    }

    private static List<Product> GenerateProducts(
        int count,
        IReadOnlyList<Category> categories,
        IReadOnlyList<Drop> drops,
        Faker fakerEn,
        Faker fakerUk)
    {
        var products = new List<Product>(count);
        var typeCategories = categories.Where(c => !c.ShowOnHome).ToList();
        var audienceCategories = categories.Where(c => c.Slug is "man" or "women").ToList();
        var limitedCategory = categories.FirstOrDefault(c => c.Slug == "limited");

        for (var i = 1; i <= count; i++)
        {
            var category = fakerEn.PickRandom<Category>(typeCategories.Count > 0 ? typeCategories : categories);

            var titleEn = $"{fakerEn.Commerce.ProductAdjective()} {fakerEn.Commerce.ProductMaterial()} {category.Name.En}";
            var titleUk = $"{fakerUk.Commerce.ProductAdjective()} {fakerUk.Commerce.ProductMaterial().ToLowerInvariant()} {category.Name.Uk.ToLowerInvariant()}";
            var slug = $"{fakerEn.Lorem.Slug()}-{i}";
            var baseSku = $"PRD-{i:D4}";

            var product = new Product
            {
                Slug = slug,
                Sku = baseSku,
                Title = new LocalizedText { En = titleEn, Uk = titleUk },
                Description = new LocalizedText
                {
                    En = fakerEn.Commerce.ProductDescription(),
                    Uk = fakerUk.Lorem.Paragraph(2)
                },
                Attributes = new Dictionary<string, LocalizedText>
                {
                    ["material"] = new() { En = "100% Cotton, 460 gsm", Uk = "100% Бавовна, 460 г/м²" },
                    ["fit"]      = new() { En = "Boxy Oversize",        Uk = "Боксі оверсайз" }
                },
                IsActive = true
            };

            var catSortOrder = 1;
            product.ProductCategories.Add(new ProductCategory
            {
                Product = product,
                Category = category,
                IsPrimary = true,
                SortOrder = catSortOrder++
            });

            if (audienceCategories.Count > 0)
            {
                var isUnisex = fakerEn.Random.Bool(0.25f);
                var selectedAudiences = isUnisex
                    ? audienceCategories
                    : [fakerEn.PickRandom(audienceCategories)];

                foreach (var audienceCategory in selectedAudiences)
                {
                    product.ProductCategories.Add(new ProductCategory
                    {
                        Product = product,
                        Category = audienceCategory,
                        IsPrimary = false,
                        SortOrder = catSortOrder++
                    });
                }
            }

            if (limitedCategory is not null && fakerEn.Random.Bool(0.25f))
            {
                product.ProductCategories.Add(new ProductCategory
                {
                    Product = product,
                    Category = limitedCategory,
                    IsPrimary = false,
                    SortOrder = catSortOrder++
                });
            }

            if (drops.Count > 0 && fakerEn.Random.Bool(0.6f))
            {
                product.ProductDrops.Add(new ProductDrop
                {
                    Product = product,
                    Drop = fakerEn.PickRandom<Drop>(drops)
                });
            }

            var amount = Math.Round(fakerEn.Random.Decimal(1200, 4500) / 10) * 10;
            var hasDiscount = fakerEn.Random.Bool(0.35f);
            product.Prices.Add(new ProductPrice
            {
                Product = product,
                Amount = amount,
                CompareAtAmount = hasDiscount ? amount + fakerEn.Random.Int(300, 900) : null,
                CurrencyCode = "UAH"
            });

            var chosenColors = fakerEn.PickRandom(Palette, fakerEn.Random.Int(2, 3)).ToList();
            for (var cIdx = 0; cIdx < chosenColors.Count; cIdx++)
            {
                var color = chosenColors[cIdx];
                var hexNoHash = color.Hex.TrimStart('#');

                var variant = new ProductColorVariant
                {
                    Product = product,
                    Code = color.Code,
                    Name = new LocalizedText { En = color.En, Uk = color.Uk },
                    Hex = color.Hex,
                    SortOrder = cIdx + 1,
                    Images =
                    [
                        $"https://res.cloudinary.com/la4puo8k/image/upload/v1797961154/Jacket_001.png",
                        $"https://res.cloudinary.com/la4puo8k/image/upload/v1797961154/tshirt_001.png"
                    ]
                };

                for (var sIdx = 0; sIdx < Sizes.Length; sIdx++)
                {
                    var size = Sizes[sIdx];
                    variant.StockItems.Add(new ProductStockItem
                    {
                        SizeLabel = size,
                        SizeSortOrder = sIdx + 1,
                        Sku = $"{baseSku}-{color.Code}-{size}",
                        QuantityInStock = fakerEn.Random.Bool(0.8f) ? fakerEn.Random.Int(1, 25) : 0
                    });
                }

                product.ColorVariants.Add(variant);
            }

            products.Add(product);
        }

        return products;
    }
}
