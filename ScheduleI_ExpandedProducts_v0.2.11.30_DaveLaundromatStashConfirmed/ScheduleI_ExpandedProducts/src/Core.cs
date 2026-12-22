using MelonLoader;
using S1API.Lifecycle;
using S1API.Entities;
using S1API.Products;
using S1API.Items;
using S1API.Items.Storable;
using S1API.Shops;
using S1API.Properties;
using S1API.Properties.Interfaces;
using UnityEngine;

[assembly: MelonInfo(typeof(ExpandedProducts.Core), "Expanded Products", "0.2.11.30", "Community")]
[assembly: MelonGame("TVGS", "Schedule I")]

namespace ExpandedProducts;

public sealed class Core : MelonMod, ICustomProductSaveProvider
{
    private const string Provider = "community.expandedproducts:catalog";
    private const int ProviderVersion = 1;
    private readonly List<CustomProductDefinition> _definitions = new();
    private readonly Dictionary<string, CustomProductDefinitionBuilder> _restore = new(StringComparer.OrdinalIgnoreCase);
    private bool _contentRegistered;

    public string ProviderId => Provider;
    public int MaximumDescriptorVersion => ProviderVersion;

    public override void OnInitializeMelon()
    {
        // V2 is entirely self-contained. No Harmony patches are installed against
        // the vanilla Chemistry Station or its recipe/ingredient processing flow.

        // Deliberately do not install experimental station runtime patches.
        // Chemistry Set V2 is registered separately as independent FurnitureCreator furniture.

        CustomProductSaveProviderRegistry.Register(this);
        GameLifecycle.OnPreLoad += RegisterProducts;
        GameLifecycle.OnPreLoad += ChemistrySetV2Registration.RegisterForSaveRestore;
        GameLifecycle.OnLoadComplete += DiscoverProductsAfterLoad;
        GameLifecycle.OnLoadComplete += RemoveLabSuppliesFromOrdinaryShops;
        DodgyDaveUnlockManager.Initialize();
        GameLifecycle.OnLoadComplete += ChemistrySetV2Registration.AddToShopAfterLoad;
        LoggerInstance.Msg("Expanded Products loaded; experimental station runtime hooks disabled; content registration will run when a save loads.");
    }

    public override void OnUpdate()
    {
        try { V2ProductionSystem.Tick(); }
        catch (Exception ex) { LoggerInstance.Warning("V2 production update failed: " + ex.Message); }
    }

    public override void OnGUI()
    {
        try { V2ProductionSystem.DrawInterface(); }
        catch (Exception ex) { LoggerInstance.Warning("V2 production interface failed: " + ex.Message); }
    }

    public override void OnApplicationQuit()
    {
        V2ProductionSystem.Shutdown();
        GameLifecycle.OnPreLoad -= RegisterProducts;
        GameLifecycle.OnPreLoad -= ChemistrySetV2Registration.RegisterForSaveRestore;
        GameLifecycle.OnLoadComplete -= DiscoverProductsAfterLoad;
        GameLifecycle.OnLoadComplete -= RemoveLabSuppliesFromOrdinaryShops;
        DodgyDaveUnlockManager.Shutdown();
        GameLifecycle.OnLoadComplete -= ChemistrySetV2Registration.AddToShopAfterLoad;
    }

    private void RegisterProducts()
    {
        if (_contentRegistered) return;
        _definitions.Clear();
        _restore.Clear();
        var template = ItemManager.GetDefinition("cocaine") as ProductDefinition;
        var baggie = ItemManager.GetDefinition("baggie") as PackagingDefinition;
        var jar = ItemManager.GetDefinition("jar") as PackagingDefinition;
        if (template == null || baggie == null || jar == null)
        {
            LoggerInstance.Warning("Vanilla product/packaging templates unavailable; will retry next load.");
            return;
        }

        // Entirely separate custom product kinds. Recipes and unlock progression are
        // deliberately game-fictional and do not model real-world production.
        // Base addictiveness is combined with each product effect's native addictiveness.
        // Target totals with the default effects below: ketamine ~25%, fentanyl ~60%, heroin ~90%.
        // LSD starts at exactly 0% and has no default effects; the native mixer map can add
        // the addictiveness of effects introduced by mixing-station ingredients.
        Add("lsd", "LSD", "Blotter tabs", 95, 0.00f, new Color(0.35f, 0.75f, 0.95f), template, baggie, jar, DrugType.MDMA);
        Add("ketamine", "Ketamine", "Dissociative powder", 125, 0.15f, new Color(0.62f, 0.72f, 0.9f), template, baggie, jar, DrugType.Cocaine, Property.Sedating, Property.Focused);
        Add("heroin", "Heroin", "Opioid powder", 155, 0.80f, new Color(0.72f, 0.58f, 0.42f), template, baggie, jar, DrugType.Methamphetamine, Property.Sedating, Property.Munchies);
        Add("fentanyl", "Fentanyl", "Synthetic opioid powder", 190, 0.50f, new Color(0.82f, 0.82f, 0.88f), template, baggie, jar, DrugType.Methamphetamine, Property.Sedating, Property.Focused);

        // Fictional, abstract lab supplies. These are game-only ingredients and do not
        // represent real chemicals, procedures, or real-world production methods.
        RegisterLabIngredient("community.expandedproducts:lab-solvent", "Lab Solvent", "A fictional sealed supply used by Expanded Products recipes.", 18f);
        RegisterLabIngredient("community.expandedproducts:pressed-substrate", "Pressed Substrate", "A fictional prepared base used by Expanded Products recipes.", 22f);
        RegisterLabIngredient("community.expandedproducts:catalyst-pack", "Catalyst Pack", "A fictional single-use pack for Expanded Products recipes.", 30f);

        // Chemistry Set V2 owns its recipe list and processing loop. Do not register
        // these recipes with the vanilla Chemistry Station system.



        _contentRegistered = true;
        LoggerInstance.Msg("Expanded Products registered 4 products and 3 fictional lab supplies. Chemistry Set V2 uses its own independent production system.");
    }

    private static void RegisterLabIngredient(string id, string name, string description, float price)
    {
        if (ItemManager.GetDefinition(id) != null) return;

        // These are ordinary inventory supplies. V2 transfers them from the player's
        // inventory into its own GUI input slots; they are not vanilla StationItems.
        var icon = LabSupplyVisuals.CreateIcon(id);
        S1API.Items.Storable.ItemCreator.CreateBuilder()
            .WithBasicInfo(id, name, description, ItemCategory.Ingredient)
            .WithStackLimit(20)
            .WithPricing(price, 0.25f)
            .WithLegalStatus(LegalStatus.Legal)
            .WithIcon(icon)
            .Build();
        MelonLogger.Msg($"[Expanded Products] Registered standalone inventory supply '{name}'.");
    }

    private void DiscoverProductsAfterLoad()
    {
        // Product-kind metadata only creates the Product Manager category. The
        // native app's individual List For Sale controls are populated from the
        // current save's discovered-products collection, so each custom product
        // must be explicitly discovered after the save finishes loading.
        foreach (var definition in _definitions)
        {
            try
            {
                definition.Discover(listForSale: false);
                LoggerInstance.Msg($"Discovered custom product for Product Manager: {definition.Name}.");
            }
            catch (Exception ex)
            {
                LoggerInstance.Warning($"Could not discover custom product '{definition.Name}' for Product Manager: {ex.Message}");
            }
        }
    }

    private void RemoveLabSuppliesFromOrdinaryShops()
    {
        var ids = new[]
        {
            "community.expandedproducts:lab-solvent",
            "community.expandedproducts:pressed-substrate",
            "community.expandedproducts:catalyst-pack"
        };

        string? daveShopName = NPC.Get<DodgyDave>()?.Supplier.Shop?.Name;
        foreach (var shop in ShopManager.GetAllShops())
        {
            if (shop == null) continue;
            if ((!string.IsNullOrEmpty(daveShopName) &&
                 string.Equals(shop.Name, daveShopName, StringComparison.OrdinalIgnoreCase)) ||
                shop.Name.Contains("Dodgy Dave", StringComparison.OrdinalIgnoreCase))
                continue;
            // Remove stock left behind by earlier Expanded Products versions as well
            // as ensuring these supplies are never re-added to ordinary vendors.
            foreach (var id in ids)
            {
                try { if (shop.HasItem(id)) shop.RemoveItem(id); }
                catch (Exception ex)
                {
                    LoggerInstance.Warning($"Could not remove lab supply '{id}' from shop '{shop.Name}': {ex.Message}");
                }
            }
        }
        LoggerInstance.Msg("Removed Expanded Products lab supplies from ordinary shops; they are reserved for Dodgy Dave.");
    }

    private void Add(string id, string name, string description, float price, float addictiveness, Color color,
        ProductDefinition template, PackagingDefinition baggie, PackagingDefinition jar, DrugType compatibility,
        params PropertyBase[] properties)
    {
        string kindId = $"community.expandedproducts:{id}";
        string productId = $"community.expandedproducts:{id}-product";
        var kind = new ProductKindBuilder(kindId).WithCompatibilityDrugType(compatibility).Build();

        // A native mixer map on the item builder only selects the execution strategy;
        // S1API also requires an explicit opt-in profile for the logical ProductKind.
        // PropertyColorMixing persists the mixed-property tint on generated outputs.
        new ProductMixingProfileBuilder(kind)
            .WithMixerMap(ProductMixingMap.Cocaine)
            .WithOutputFactory(output => new ProductMixingOutputDefinition(
                output.MixName,
                output.SourceKind,
                output.SourcePrice))
            .WithOutputFactoryCompatibility("community.expandedproducts:native-mix-output", 1)
            .WithPropertyColorMixing()
            .Build();

        // Register the mod-owned presentation profile before Build(). S1API keeps the
        // native interaction scaffolds but replaces the loose/held/stored/station visuals.
        var visual = ProductVisuals.Create(kindId);
        var presentation = new ProductPresentationProfileBuilder()
            .WithLooseVisual(() => visual)
            .WithHeldVisual(() => visual)
            .WithStoredVisual(() => visual)
            .WithStationVisual(() => visual)
            .WithFunctionalProductVisual(() => visual)
            .WithGeneratedIconFromLooseVisual(size: 256)
            .Build();
        ProductPresentationProfileRegistry.RegisterForProduct("community.expandedproducts", productId, presentation);
        // Mixed variants can be emitted under a generated product ID while retaining
        // this logical kind. Register the same model at kind level as well, so the
        // generated mix cannot fall back to the borrowed vanilla cocaine presentation.
        ProductPresentationProfileRegistry.RegisterForProductKind("community.expandedproducts", kind, presentation);

        var builder = CustomProductItemCreator.CreateBuilder(productId, kind)
            .WithName(name)
            .WithDescription(description)
            .WithProductPrice(price)
            .WithProperties(properties)
            .WithLegalStatus(LegalStatus.Illegal)
            .WithBaseAddictiveness(addictiveness)
            .WithDefaultQuality(Quality.Premium)
            .WithRepresentationsFrom(template)
            .WithValidPackaging(baggie, jar)
            .WithEffectDurations(playerSeconds: 180, npcSeconds: 240)
            .WithNativeMixerMap(ProductMixingMap.Cocaine)
            .WithSaveProvider(Provider, ProviderVersion, id);
        var definition = builder.Build();
        // Supply the same mod-owned product visual inside native baggies and jars.
        // S1API clones this source into each package context; the working product
        // presentation and native packaging interactions remain untouched.
        var packageContent = new ProductPackagingContentProfileBuilder()
            .WithContent(() => visual)
            .Build();
        ProductPackagingContentProfileRegistry.Register("community.expandedproducts", productId, "baggie", packageContent);
        ProductPackagingContentProfileRegistry.Register("community.expandedproducts", productId, "jar", packageContent);
        // Generated mixed variants receive native-generated product IDs, so the
        // product-specific entries above cannot match them. Register a logical-kind
        // fallback for each package type; S1API resolves this when a mixed variant
        // is packed, preserving the source product's custom mesh instead of the
        // borrowed vanilla fallback (the white square).
        ProductPackagingContentProfileRegistry.RegisterForProductKind("community.expandedproducts", kindId, "baggie", packageContent);
        ProductPackagingContentProfileRegistry.RegisterForProductKind("community.expandedproducts", kindId, "jar", packageContent);
        _definitions.Add(definition);
        _restore[id] = builder;
        try
        {
            var icon = definition.Icon;
            if (icon != null)
                new ProductKindMetadataBuilder(kind).WithDisplayName(name).WithColor(color).WithIcon(icon)
                    .WithSortOrder(200).WithProductManagerVisibility().Build();
        }
        catch (Exception ex) { LoggerInstance.Warning($"{name} Product Manager metadata deferred: {ex.Message}"); }
        LoggerInstance.Msg($"Registered custom product kind: {name} ({kindId}).");
    }

    public CustomProductDefinitionBuilder? Restore(CustomProductSaveDescriptor descriptor)
    {
        if (descriptor.ProviderVersion is < 1 or > ProviderVersion) return null;
        if (!_restore.TryGetValue(descriptor.ProviderData, out var builder)) return null;
        return builder;
    }
}
