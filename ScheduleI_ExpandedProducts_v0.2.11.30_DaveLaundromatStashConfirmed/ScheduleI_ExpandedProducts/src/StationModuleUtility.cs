using System.Collections;
using System.Reflection;
using UnityEngine;

namespace ExpandedProducts;

/// <summary>
/// Reads the native StationItem module list through the game's own GetModule<T>()
/// API. IngredientModule and PourableModule are modules owned by StationItem;
/// they are not ordinary child MonoBehaviours, so searching GetComponentsInChildren
/// for those types gives false negatives.
/// </summary>
internal static class StationModuleUtility
{
    private const BindingFlags InstanceFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    public static bool HasModule(GameObject prefab, string moduleName)
        => GetModule(prefab, moduleName) != null;

    public static IReadOnlyList<Transform> GetVisualAnchors(GameObject stationItemRoot, string moduleName)
    {
        var anchors = new List<Transform>();
        if (string.Equals(moduleName, "IngredientModule", StringComparison.Ordinal))
        {
            var module = GetModule(stationItemRoot, moduleName);
            var pieces = ReadMember(module, "Pieces");
            foreach (var piece in Enumerate(pieces))
            {
                Transform? pieceTransform = piece switch
                {
                    Component component when component != null => component.transform,
                    GameObject gameObject when gameObject != null => gameObject.transform,
                    _ => null
                };
                if (pieceTransform != null && !anchors.Contains(pieceTransform))
                    anchors.Add(pieceTransform);
            }
        }

        if (anchors.Count == 0)
        {
            // Pourable items have one draggable. Keep the model on that object so
            // the visual follows the native pour interaction rather than staying
            // behind on the StationItem root.
            var draggable = FindComponent(stationItemRoot, "Draggable");
            anchors.Add(draggable != null ? draggable.transform : stationItemRoot.transform);
        }
        return anchors;
    }

    private static object? GetModule(GameObject prefab, string moduleName)
    {
        if (prefab == null) return null;
        var stationItem = prefab.GetComponents<Component>()
            .FirstOrDefault(component => component != null && component.GetType().Name == "StationItem");
        if (stationItem == null) return null;

        // StationItem.Modules is the authoritative list. Check it first so the
        // donor test does not depend on IL2CPP's generic reflection support.
        var modules = ReadMember(stationItem, "Modules");
        var listedModule = Enumerate(modules)
            .FirstOrDefault(module => module != null && module.GetType().Name == moduleName);
        if (listedModule != null) return listedModule;

        var assembly = stationItem.GetType().Assembly;
        var moduleType = assembly.GetType("Il2CppScheduleOne.StationFramework." + moduleName)
            ?? assembly.GetType("ScheduleOne.StationFramework." + moduleName);
        if (moduleType == null)
        {
            try
            {
                moduleType = assembly.GetTypes().FirstOrDefault(type => type.Name == moduleName);
            }
            catch (ReflectionTypeLoadException exception)
            {
                moduleType = exception.Types.FirstOrDefault(type => type != null && type.Name == moduleName);
            }
        }
        if (moduleType == null) return null;

        var getModule = stationItem.GetType().GetMethods(InstanceFlags)
            .FirstOrDefault(method => method.Name == "GetModule"
                && method.IsGenericMethodDefinition
                && method.GetParameters().Length == 0);
        if (getModule != null)
        {
            try
            {
                return getModule.MakeGenericMethod(moduleType).Invoke(stationItem, null);
            }
            catch
            {
                // The Modules collection was already checked above; this runtime
                // variant did not expose an invokable generic wrapper.
            }
        }

        return null;
    }

    private static Component? FindComponent(GameObject root, string typeName)
        => root.GetComponentsInChildren<Component>(true)
            .FirstOrDefault(component => component != null && component.GetType().Name == typeName);

    private static object? ReadMember(object? target, string name)
    {
        if (target == null) return null;
        var type = target.GetType();
        var property = type.GetProperty(name, InstanceFlags);
        if (property != null)
        {
            try { return property.GetValue(target); }
            catch { }
        }
        var field = type.GetField(name, InstanceFlags);
        if (field != null)
        {
            try { return field.GetValue(target); }
            catch { }
        }
        return null;
    }

    private static IEnumerable<object?> Enumerate(object? collection)
    {
        if (collection == null) yield break;
        if (collection is IEnumerable enumerable)
        {
            foreach (var value in enumerable) yield return value;
            yield break;
        }

        // IL2CPP collection wrappers generally implement IEnumerable, but support
        // Count/Item as a fallback for wrapper versions that do not.
        var countValue = ReadMember(collection, "Count");
        if (countValue == null || !int.TryParse(countValue.ToString(), out int count)) yield break;
        var indexer = collection.GetType().GetProperty("Item", InstanceFlags);
        if (indexer == null) yield break;
        for (int i = 0; i < count; i++)
        {
            object? value = null;
            try { value = indexer.GetValue(collection, new object[] { i }); }
            catch { }
            yield return value;
        }
    }
}
