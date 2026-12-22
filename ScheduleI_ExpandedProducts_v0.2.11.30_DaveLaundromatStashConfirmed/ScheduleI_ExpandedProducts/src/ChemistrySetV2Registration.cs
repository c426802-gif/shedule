using System.Reflection;
using S1API.Items;
using S1API.Shops;
using UnityEngine;

namespace ExpandedProducts;

/// <summary>
/// Registers Chemistry Set V2 as genuinely new furniture. This code never clones,
/// reads, patches, or replaces the vanilla Chemistry Station prefab or components.
/// The vanilla item is inspected only to identify the shop that already sells it.
/// </summary>
internal static class ChemistrySetV2Registration
{
    internal const string ItemId = "community.expandedproducts:chemistry-set-v2";
    private const string DisplayName = "Chemistry Set V2";
    private const float PurchasePrice = 2500f;
    private static bool _registered;
    private static bool _shopAdded;

    private const BindingFlags StaticFlags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    private const BindingFlags InstanceFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    // Register before the game restores saved furniture so the native buildable
    // save system can resolve this stable item ID during world reconstruction.
    public static void RegisterForSaveRestore() => Register();

    // Shop objects are populated after the save finishes loading.
    public static void AddToShopAfterLoad() => AddToShop();

    private static void Register()
    {
        if (_registered || ItemManager.GetDefinition(ItemId) != null)
        {
            _registered = true;
            return;
        }

        GameObject? model = null;
        try
        {
            // FurnitureCreator.CreateBuilder() is the S1API from-scratch path.
            // Reflection keeps the source compatible with the installed 3.2.x
            // assembly while still requiring the real FurnitureCreator API.
            Type creatorType = FindType("FurnitureCreator", "S1API.Items.Buildable")
                ?? throw new TypeLoadException("S1API.Items.Buildable.FurnitureCreator was not found. Update S1API to a build exposing custom furniture.");
            MethodInfo createBuilder = creatorType.GetMethod("CreateBuilder", StaticFlags, null, Type.EmptyTypes, null)
                ?? throw new MissingMethodException(creatorType.FullName, "CreateBuilder()");
            object builder = createBuilder.Invoke(null, null)
                ?? throw new InvalidOperationException("FurnitureCreator.CreateBuilder() returned null.");

            model = ChemistryTableV2Visuals.CreateStandaloneModel();
            // Add the interaction to the source hierarchy BEFORE FurnitureCreator
            // generates the placed/stored prefab copies. This avoids global scene
            // scans every few seconds and guarantees the prompt is part of the V2
            // furniture hierarchy rather than relying on runtime object discovery.
            V2ProductionSystem.AttachInteractionRelay(model);
            InvokeRequired(builder, "WithBasicInfo", ItemId, DisplayName,
                "A completely independent chemistry workbench with its own model and placement footprint.");
            InvokeRequired(builder, "WithModel", model);
            InvokeRequired(builder, "WithPlacement", ParseEnumParameter(builder, "WithPlacement", "Grid"));
            InvokeRequired(builder, "WithFootprint", 4, 2);
            InvokeRequired(builder, "WithBuildSound", ParseEnumParameter(builder, "WithBuildSound", "Metal"));
            InvokeRequired(builder, "WithPricing", PurchasePrice, 0.5f);
            InvokeRequired(builder, "WithStackLimit", 1);
            InvokeOptional(builder, "WithGeneratedIcon");
            InvokeRequired(builder, "Build");

            _registered = ItemManager.GetDefinition(ItemId) != null;
            if (!_registered)
                throw new InvalidOperationException("FurnitureCreator.Build() returned, but the new item ID is not registered.");

            MelonLoader.MelonLogger.Msg("[Expanded Products] Registered Chemistry Set V2 as new independent furniture (no vanilla prefab clone). ($2,500)");
        }
        catch (Exception ex)
        {
            MelonLoader.MelonLogger.Error("[Expanded Products] Independent Chemistry Set V2 registration failed: " + Unwrap(ex));
        }
        finally
        {
            // FurnitureCreator has copied the supplied mod-owned model into its
            // generated placed/stored/ghost representations. Release the source.
            if (model != null) UnityEngine.Object.Destroy(model);
        }
    }

    private static void AddToShop()
    {
        if (_shopAdded) return;
        var item = ItemManager.GetDefinition(ItemId);
        if (item == null) return;

        try
        {
            // Oscar's Store is the in-game vendor for the original Chemistry Station.
            // We target the vendor by its display name, so V2 has no dependency on
            // the vanilla station definition, prefab, ID, or runtime components.
            var shops = ShopManager.GetAllShops()
                .Where(shop => shop != null && shop.Name.Contains("Oscar", StringComparison.OrdinalIgnoreCase))
                .ToArray();
            if (shops.Length == 0)
                throw new InvalidOperationException("Oscar's Store is not loaded yet; shop insertion will retry after the next load.");

            foreach (var shop in shops)
                if (!shop.HasItem(ItemId)) shop.AddItem(item, PurchasePrice);

            _shopAdded = shops.All(shop => shop.HasItem(ItemId));
            if (_shopAdded)
                MelonLoader.MelonLogger.Msg("[Expanded Products] Added independent Chemistry Set V2 to: " + string.Join(", ", shops.Select(shop => shop.Name)));
            else
                MelonLoader.MelonLogger.Warning("[Expanded Products] Chemistry Set V2 registration succeeded, but shop insertion was not confirmed; it will retry after the next load.");
        }
        catch (Exception ex)
        {
            MelonLoader.MelonLogger.Warning("[Expanded Products] Chemistry Set V2 shop insertion failed: " + Unwrap(ex));
        }
    }

    private static object ParseEnumParameter(object builder, string methodName, string enumValue)
    {
        var method = builder.GetType().GetMethods(InstanceFlags)
            .FirstOrDefault(candidate => candidate.Name == methodName && candidate.GetParameters().Length == 1)
            ?? throw new MissingMethodException(builder.GetType().FullName, methodName);
        Type enumType = method.GetParameters()[0].ParameterType;
        if (!enumType.IsEnum) throw new InvalidOperationException(methodName + " does not accept an enum parameter.");
        return Enum.Parse(enumType, enumValue, ignoreCase: true);
    }

    private static void InvokeRequired(object target, string name, params object[] args)
    {
        var method = target.GetType().GetMethods(InstanceFlags)
            .FirstOrDefault(candidate => candidate.Name == name && ParametersMatch(candidate.GetParameters(), args));
        if (method == null)
            throw new MissingMethodException(target.GetType().FullName, name + "(" + string.Join(",", args.Select(a => a.GetType().Name)) + ")");
        object? result = method.Invoke(target, args);
        // Fluent builder methods return the same builder. Build() returns a definition.
        if (result != null && name != "Build") { /* builder state is already updated */ }
    }

    private static void InvokeOptional(object target, string name)
    {
        var method = target.GetType().GetMethods(InstanceFlags)
            .FirstOrDefault(candidate => candidate.Name == name && candidate.GetParameters().Length == 0);
        method?.Invoke(target, null);
    }

    private static bool ParametersMatch(ParameterInfo[] parameters, object[] args)
    {
        if (parameters.Length != args.Length) return false;
        for (int i = 0; i < parameters.Length; i++)
        {
            Type expected = Nullable.GetUnderlyingType(parameters[i].ParameterType) ?? parameters[i].ParameterType;
            if (!expected.IsInstanceOfType(args[i]) && !(expected == typeof(float) && args[i] is int)) return false;
        }
        return true;
    }

    private static object? ReadMember(object? target, string name)
    {
        if (target == null) return null;
        try
        {
            var type = target.GetType();
            var property = type.GetProperty(name, InstanceFlags);
            if (property != null && property.GetIndexParameters().Length == 0) return property.GetValue(target);
            return type.GetField(name, InstanceFlags)?.GetValue(target);
        }
        catch { return null; }
    }

    private static Type? FindType(string name, string preferredNamespace)
    {
        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            try
            {
                var match = assembly.GetTypes().FirstOrDefault(type => type.Name == name && type.Namespace == preferredNamespace);
                if (match != null) return match;
            }
            catch (ReflectionTypeLoadException ex)
            {
                var match = ex.Types.FirstOrDefault(type => type != null && type.Name == name && type.Namespace == preferredNamespace);
                if (match != null) return match;
            }
            catch { }
        }
        return null;
    }

    private static string Unwrap(Exception ex)
    {
        while (ex is TargetInvocationException tie && tie.InnerException != null) ex = tie.InnerException;
        return ex.ToString();
    }
}
