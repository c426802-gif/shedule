using UnityEngine;

namespace ExpandedProducts;

/// <summary>
/// Runtime-created, mod-owned presentation meshes for the four fixed custom products.
/// S1API clones these sources into loose, held, stored, station and functional contexts.
/// </summary>
internal static class ProductVisuals
{
    private static readonly List<GameObject> Sources = new();
    private static readonly List<Material> Materials = new();

    public static GameObject Create(string id)
    {
        var holder = new GameObject("ExpandedProducts_" + id.Replace(':', '_') + "_VisualHolder");
        holder.transform.position = new Vector3(0f, -10000f - Sources.Count * 5f, 0f);
        UnityEngine.Object.DontDestroyOnLoad(holder);
        var root = new GameObject("ExpandedProducts_" + id.Replace(':', '_') + "_VisualSource");
        root.transform.SetParent(holder.transform, false);
        // Product presentation callbacks clone this source into held/loose/stored
        // contexts. Keep the mesh at the scale used by vanilla packaged products.
        // Blotter is a thin, small paper tab; its source mesh is wider than powder/pill models.
        // Use a smaller presentation scale so it fits cleanly inside the standard baggie and jar.
        root.transform.localScale = Vector3.one * (id.EndsWith(":lsd", StringComparison.Ordinal) ? 0.075f : 0.20f);

        if (id.EndsWith(":lsd", StringComparison.Ordinal)) BuildBlotter(root.transform);
        else if (id.EndsWith(":ketamine", StringComparison.Ordinal)) BuildCrystalPile(root.transform);
        else if (id.EndsWith(":heroin", StringComparison.Ordinal)) BuildRockSlabs(root.transform);
        else BuildRoundPill(root.transform);

        Sources.Add(holder);
        return root;
    }

    private static void BuildBlotter(Transform p)
    {
        var dark = Mat(new Color(0.12f, 0.10f, 0.25f));
        var paper = Mat(new Color(0.92f, 0.88f, 0.96f));
        var colors = new[] { new Color(0.90f, 0.28f, 0.48f), new Color(0.25f, 0.68f, 0.88f), new Color(0.95f, 0.72f, 0.25f), new Color(0.42f, 0.75f, 0.48f) };
        Part(PrimitiveType.Cube, p, "Blotter sheet", new Vector3(0, 0.02f, 0), new Vector3(0.58f, 0.045f, 0.43f), dark);
        Part(PrimitiveType.Cube, p, "Blotter paper face", new Vector3(0, 0.047f, -0.006f), new Vector3(0.54f, 0.012f, 0.39f), paper);
        for (int y = 0; y < 3; y++)
            for (int x = 0; x < 4; x++)
                Part(PrimitiveType.Cube, p, "Printed tab " + (y * 4 + x), new Vector3(-0.195f + x * 0.13f, 0.058f, -0.125f + y * 0.12f), new Vector3(0.105f, 0.009f, 0.095f), Mat(colors[(x + y) % colors.Length]));
    }

    private static void BuildCrystalPile(Transform p)
    {
        // Individual tiny white crystals. Kept low and compact so they fit inside
        // the normal baggie/jar presentation instead of filling the whole package.
        var crystal = Mat(new Color(0.91f, 0.94f, 0.96f));
        var bright = Mat(new Color(1.00f, 1.00f, 0.98f));
        var cool = Mat(new Color(0.77f, 0.84f, 0.91f));
        var shadow = Mat(new Color(0.66f, 0.73f, 0.80f));

        var shards = new[]
        {
            (new Vector3(-0.055f,0.018f,-0.025f), new Vector3(0.025f,0.040f,0.022f), new Vector3(18f,0f,32f), crystal),
            (new Vector3(-0.020f,0.022f,0.018f), new Vector3(0.022f,0.045f,0.020f), new Vector3(0f,0f,-28f), bright),
            (new Vector3(0.018f,0.018f,-0.030f), new Vector3(0.025f,0.035f,0.020f), new Vector3(35f,0f,22f), cool),
            (new Vector3(0.052f,0.020f,0.010f), new Vector3(0.022f,0.042f,0.018f), new Vector3(0f,0f,38f), bright),
            (new Vector3(0.060f,0.016f,-0.020f), new Vector3(0.020f,0.032f,0.018f), new Vector3(24f,0f,-18f), crystal),
            (new Vector3(-0.065f,0.014f,0.025f), new Vector3(0.020f,0.030f,0.018f), new Vector3(0f,0f,-42f), cool),
            (new Vector3(-0.005f,0.035f,0.005f), new Vector3(0.020f,0.036f,0.018f), new Vector3(12f,0f,55f), bright),
            (new Vector3(0.030f,0.034f,-0.005f), new Vector3(0.018f,0.032f,0.016f), new Vector3(0f,0f,-52f), crystal),
            (new Vector3(-0.040f,0.012f,-0.045f), new Vector3(0.018f,0.025f,0.016f), new Vector3(30f,0f,12f), bright),
            (new Vector3(0.012f,0.012f,0.045f), new Vector3(0.020f,0.027f,0.016f), new Vector3(0f,0f,42f), shadow),
            (new Vector3(0.052f,0.012f,0.035f), new Vector3(0.018f,0.024f,0.015f), new Vector3(18f,0f,-25f), bright),
            (new Vector3(-0.070f,0.010f,-0.005f), new Vector3(0.016f,0.022f,0.015f), new Vector3(0f,0f,28f), crystal)
        };
        int index = 0;
        foreach (var shard in shards)
        {
            var go = Part(PrimitiveType.Cube, p, "Small white crystal " + (++index), shard.Item1, shard.Item2, shard.Item4);
            go.transform.localRotation = Quaternion.Euler(shard.Item3);
        }
    }

    private static void BuildRockSlabs(Transform p)
    {
        var deepBrown = Mat(new Color(0.27f, 0.16f, 0.095f));
        var brown = Mat(new Color(0.43f, 0.27f, 0.16f));
        var warm = Mat(new Color(0.55f, 0.36f, 0.22f));
        var edge = Mat(new Color(0.34f, 0.22f, 0.14f));
        var glint = Mat(new Color(0.82f, 0.69f, 0.48f));
        var paleGlint = Mat(new Color(0.94f, 0.84f, 0.66f));
        foreach (var mat in new[] { glint, paleGlint })
        {
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0.72f);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.72f);
        }

        // Several separate, small broken rock pieces rather than broad slabs.
        // The compact footprint leaves room for the product inside packaging.
        var rocks = new[]
        {
            (new Vector3(-0.060f,0.018f,-0.020f), new Vector3(0.075f,0.030f,0.052f), new Vector3(8f,0f,24f), brown),
            (new Vector3(0.005f,0.022f,-0.012f), new Vector3(0.080f,0.032f,0.055f), new Vector3(-5f,0f,-17f), deepBrown),
            (new Vector3(0.060f,0.017f,0.025f), new Vector3(0.060f,0.027f,0.048f), new Vector3(12f,0f,31f), warm),
            (new Vector3(-0.025f,0.045f,0.025f), new Vector3(0.065f,0.028f,0.045f), new Vector3(-12f,0f,-28f), warm),
            (new Vector3(0.045f,0.045f,-0.025f), new Vector3(0.052f,0.025f,0.040f), new Vector3(14f,0f,18f), brown),
            (new Vector3(-0.075f,0.014f,0.035f), new Vector3(0.045f,0.022f,0.035f), new Vector3(0f,0f,-36f), edge)
        };
        int index = 0;
        foreach (var rock in rocks)
        {
            var go = Part(PrimitiveType.Cube, p, "Small brown rock " + (++index), rock.Item1, rock.Item2, rock.Item4);
            go.transform.localRotation = Quaternion.Euler(rock.Item3);
        }
        Part(PrimitiveType.Sphere, p, "Small rock chip A", new Vector3(-0.080f,0.028f,-0.005f), new Vector3(0.030f,0.020f,0.026f), brown);
        Part(PrimitiveType.Sphere, p, "Small rock chip B", new Vector3(0.075f,0.026f,-0.005f), new Vector3(0.026f,0.018f,0.024f), deepBrown);
        Part(PrimitiveType.Sphere, p, "Small rock chip C", new Vector3(0.005f,0.055f,0.010f), new Vector3(0.030f,0.016f,0.024f), edge);

        // Sparse tiny warm flecks give the brown pieces a restrained glimmer.
        var flecks = new[]
        {
            new Vector3(-0.065f,0.035f,-0.035f), new Vector3(-0.025f,0.060f,-0.025f),
            new Vector3(0.010f,0.064f,-0.010f), new Vector3(0.055f,0.055f,0.010f),
            new Vector3(0.070f,0.035f,0.035f), new Vector3(-0.010f,0.048f,0.040f)
        };
        for (int i = 0; i < flecks.Length; i++)
        {
            var size = i % 3 == 0 ? 0.007f : 0.005f;
            Part(PrimitiveType.Sphere, p, "Subtle rock glimmer " + i, flecks[i], new Vector3(size, size * 0.55f, size), i % 2 == 0 ? glint : paleGlint);
        }
    }

    private static void BuildRoundPill(Transform p)
    {
        var pill = Mat(new Color(0.91f, 0.93f, 0.95f));
        var edge = Mat(new Color(0.75f, 0.80f, 0.84f));
        // A single small, round tablet. The shallow cylinder gives it a pill-like
        // profile without a packet, capsule, or oversized wrapper.
        var body = Part(PrimitiveType.Cylinder, p, "Small round tablet", new Vector3(0f, 0.018f, 0f), new Vector3(0.105f, 0.018f, 0.105f), pill);
        body.transform.localRotation = Quaternion.Euler(0f, 0f, 0f);
        // A subtle inset-looking score mark across the top face.
        Part(PrimitiveType.Cube, p, "Tablet score mark", new Vector3(0f, 0.0365f, 0f), new Vector3(0.105f, 0.002f, 0.006f), edge);
    }

    private static GameObject Part(PrimitiveType type, Transform parent, string name, Vector3 position, Vector3 scale, Material material)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = scale;
        var renderer = go.GetComponent<Renderer>();
        renderer.sharedMaterial = material;
        var collider = go.GetComponent<Collider>();
        if (collider != null) UnityEngine.Object.Destroy(collider);
        return go;
    }

    private static Material Mat(Color color)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard") ?? Shader.Find("Sprites/Default");
        var material = new Material(shader) { color = color };
        Materials.Add(material);
        return material;
    }
}
