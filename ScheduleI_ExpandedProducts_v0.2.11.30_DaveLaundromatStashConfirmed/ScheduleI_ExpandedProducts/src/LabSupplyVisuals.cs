using UnityEngine;

namespace ExpandedProducts;

/// <summary>
/// Small, self-contained visual assets for the fictional Expanded Products lab supplies.
/// Icons are drawn at runtime and station visuals are assembled from Unity primitives,
/// avoiding external bundles and preserving the native StationItem component.
/// </summary>
internal static class LabSupplyVisuals
{
    private const int IconSize = 128;
    private static readonly List<Texture2D> Textures = new();
    private static readonly List<Sprite> Sprites = new();

    public static Sprite CreateIcon(string id)
    {
        var pixels = new Color32[IconSize * IconSize];
        var transparent = new Color32(0, 0, 0, 0);
        Array.Fill(pixels, transparent);

        // Soft dark backing keeps the icon readable against both light and dark UI.
        Circle(pixels, 64, 64, 57, new Color32(27, 34, 43, 255));
        Circle(pixels, 64, 64, 52, new Color32(48, 59, 70, 255));

        if (id.EndsWith("lab-solvent", StringComparison.Ordinal))
            DrawBottle(pixels);
        else if (id.EndsWith("pressed-substrate", StringComparison.Ordinal))
            DrawStack(pixels);
        else
            DrawPack(pixels);

        var texture = new Texture2D(IconSize, IconSize, TextureFormat.RGBA32, false);
        texture.name = "ExpandedProducts_" + id.Replace(':', '_') + "_Icon";
        texture.SetPixels32(pixels);
        texture.Apply(false, false);
        var sprite = Sprite.Create(texture, new Rect(0, 0, IconSize, IconSize), new Vector2(0.5f, 0.5f), 100f);
        sprite.name = texture.name;
        Textures.Add(texture);
        Sprites.Add(sprite);
        return sprite;
    }

    public static GameObject CreateStationVisual(string id, GameObject donorPrefab, string moduleName)
    {
        var root = UnityEngine.Object.Instantiate(donorPrefab);
        root.name = "ExpandedProducts_" + id.Replace(':', '_') + "_StationItem";
        // Keep the donor's StationItem interaction components AND colliders intact.
        // The previous version disabled every collider, making these items impossible
        // to pick up / place into the Chemistry Station input area.
        foreach (var renderer in root.GetComponentsInChildren<Renderer>(true)) renderer.enabled = false;

        // The primitive dimensions below are authored at roughly tabletop scale.
        // Schedule I ingredient prefabs use much smaller local dimensions.
        // IngredientModule owns multiple IngredientPiece objects. The Chemistry
        // Station drags/dissolves those pieces individually, so a model attached
        // only to the first Draggable can be left behind or hidden when the task
        // creates its active piece objects. Put a copy on every native piece.
        // PourableModule returns its single Draggable anchor from the same helper.
        var anchors = StationModuleUtility.GetVisualAnchors(root, moduleName);
        int visualIndex = 0;
        foreach (var anchor in anchors)
        {
            if (anchor == null) continue;
            var visualRoot = new GameObject("ExpandedProducts_StationVisual_" + visualIndex++);
            visualRoot.transform.SetParent(anchor, false);
            visualRoot.transform.localPosition = Vector3.zero;
            visualRoot.transform.localRotation = Quaternion.identity;
            visualRoot.transform.localScale = Vector3.one * 0.22f;

            if (id.EndsWith("lab-solvent", StringComparison.Ordinal))
                BuildBottle(visualRoot.transform);
            else if (id.EndsWith("pressed-substrate", StringComparison.Ordinal))
                BuildStack(visualRoot.transform);
            else
                BuildPack(visualRoot.transform);
        }

        MelonLoader.MelonLogger.Msg($"[Expanded Products] Built {visualIndex} custom station visual anchor(s) for {id} ({moduleName}).");
        return root;
    }

    public static void AttachRuntimeVisuals(string id, GameObject stationItemRoot, string moduleName)
    {
        if (stationItemRoot == null) return;

        // The Chemistry Station can re-enable inherited donor renderers while it
        // initializes a station item. Hide those meshes again, but never hide our
        // own custom models.
        foreach (var renderer in stationItemRoot.GetComponentsInChildren<Renderer>(true))
        {
            if (renderer == null) continue;
            bool custom = false;
            Transform? current = renderer.transform;
            while (current != null && current != stationItemRoot.transform)
            {
                if (current.name.StartsWith("ExpandedProducts_StationVisual", StringComparison.Ordinal))
                {
                    custom = true;
                    break;
                }
                current = current.parent;
            }
            renderer.enabled = custom;
        }

        var anchors = StationModuleUtility.GetVisualAnchors(stationItemRoot, moduleName);
        int attached = 0;
        foreach (var anchor in anchors)
        {
            if (anchor == null) continue;
            Transform? existing = null;
            for (int childIndex = 0; childIndex < anchor.childCount; childIndex++)
            {
                Transform child = anchor.GetChild(childIndex);
                if (child.name.StartsWith("ExpandedProducts_StationVisual", StringComparison.Ordinal) ||
                    child.name == "ExpandedProducts_RuntimeStationVisual")
                {
                    existing = child;
                    break;
                }
            }
            if (existing == null)
            {
                var visual = new GameObject("ExpandedProducts_RuntimeStationVisual");
                visual.transform.SetParent(anchor, false);
                visual.transform.localPosition = Vector3.zero;
                visual.transform.localRotation = Quaternion.identity;
                visual.transform.localScale = Vector3.one * 0.22f;
                if (id.EndsWith("lab-solvent", StringComparison.Ordinal)) BuildBottle(visual.transform);
                else if (id.EndsWith("pressed-substrate", StringComparison.Ordinal)) BuildStack(visual.transform);
                else BuildPack(visual.transform);
            }
            else
            {
                foreach (var renderer in existing.GetComponentsInChildren<Renderer>(true))
                    if (renderer != null) renderer.enabled = true;
            }
            attached++;
        }

        MelonLoader.MelonLogger.Msg($"[Expanded Products] Reapplied {attached} visible custom model(s) to active {moduleName} for {id}.");
    }

    private static void BuildBottle(Transform parent)
    {
        // Compact reagent bottle: tinted glass body, visible liquid, shoulder,
        // narrow neck, ribbed screw cap and a simple front label.
        var glass = Mat(new Color(0.12f, 0.48f, 0.68f));
        var liquid = Mat(new Color(0.20f, 0.76f, 0.88f));
        var dark = Mat(new Color(0.07f, 0.20f, 0.28f));
        var cap = Mat(new Color(0.78f, 0.83f, 0.84f));
        var label = Mat(new Color(0.88f, 0.92f, 0.88f));
        var ink = Mat(new Color(0.08f, 0.25f, 0.32f));

        Part(PrimitiveType.Cylinder, parent, "Bottle glass body", new Vector3(0, 0.19f, 0), new Vector3(0.43f, 0.46f, 0.43f), glass);
        Part(PrimitiveType.Sphere, parent, "Bottle rounded shoulder", new Vector3(0, 0.43f, 0), new Vector3(0.43f, 0.34f, 0.43f), glass);
        Part(PrimitiveType.Cylinder, parent, "Bottle neck", new Vector3(0, 0.66f, 0), new Vector3(0.19f, 0.19f, 0.19f), dark);
        Part(PrimitiveType.Cylinder, parent, "Bottle liquid window", new Vector3(0, 0.12f, 0), new Vector3(0.435f, 0.24f, 0.435f), liquid);
        Part(PrimitiveType.Cylinder, parent, "Bottle cap", new Vector3(0, 0.79f, 0), new Vector3(0.24f, 0.12f, 0.24f), cap);
        for (int i = 0; i < 6; i++)
        {
            float angle = i * 60f;
            var rib = Part(PrimitiveType.Cube, parent, "Cap grip " + i, new Vector3(0, 0.79f, 0), new Vector3(0.035f, 0.105f, 0.255f), dark);
            rib.transform.localRotation = Quaternion.Euler(0, angle, 0);
        }
        Part(PrimitiveType.Cube, parent, "Bottle front label", new Vector3(0, 0.27f, -0.218f), new Vector3(0.30f, 0.20f, 0.018f), label);
        Part(PrimitiveType.Cube, parent, "Bottle label stripe", new Vector3(0, 0.30f, -0.231f), new Vector3(0.20f, 0.025f, 0.008f), ink);
        Part(PrimitiveType.Cube, parent, "Bottle label mark", new Vector3(0, 0.235f, -0.231f), new Vector3(0.12f, 0.018f, 0.008f), ink);
    }

    private static void BuildStack(Transform parent)
    {
        // Three individually visible pressed sheets with darker cut edges and
        // a pair of narrow paper bands to make the stack read clearly in-game.
        var paper = Mat(new Color(0.88f, 0.82f, 0.64f));
        var pale = Mat(new Color(0.96f, 0.91f, 0.76f));
        var edge = Mat(new Color(0.57f, 0.48f, 0.32f));
        var band = Mat(new Color(0.70f, 0.62f, 0.43f));
        Part(PrimitiveType.Cube, parent, "Substrate bottom edge", new Vector3(0, 0.075f, 0), new Vector3(0.64f, 0.13f, 0.50f), edge);
        Part(PrimitiveType.Cube, parent, "Substrate lower sheet", new Vector3(0, 0.15f, 0), new Vector3(0.64f, 0.11f, 0.50f), paper);
        Part(PrimitiveType.Cube, parent, "Substrate middle edge", new Vector3(0.012f, 0.245f, 0.008f), new Vector3(0.64f, 0.08f, 0.50f), edge);
        Part(PrimitiveType.Cube, parent, "Substrate middle sheet", new Vector3(0.012f, 0.29f, 0.008f), new Vector3(0.64f, 0.10f, 0.50f), pale);
        Part(PrimitiveType.Cube, parent, "Substrate top edge", new Vector3(-0.012f, 0.375f, -0.008f), new Vector3(0.64f, 0.08f, 0.50f), edge);
        Part(PrimitiveType.Cube, parent, "Substrate top sheet", new Vector3(-0.012f, 0.42f, -0.008f), new Vector3(0.64f, 0.10f, 0.50f), paper);
        Part(PrimitiveType.Cube, parent, "Substrate left band", new Vector3(-0.18f, 0.255f, -0.255f), new Vector3(0.055f, 0.40f, 0.012f), band);
        Part(PrimitiveType.Cube, parent, "Substrate right band", new Vector3(0.18f, 0.255f, -0.255f), new Vector3(0.055f, 0.40f, 0.012f), band);
    }

    private static void BuildPack(Transform parent)
    {
        // Flat sealed foil pouch with folded side seams, crimped top and a
        // contrasting printed label on the visible face.
        var wrapper = Mat(new Color(0.22f, 0.57f, 0.43f));
        var wrapperLight = Mat(new Color(0.35f, 0.72f, 0.55f));
        var seal = Mat(new Color(0.82f, 0.86f, 0.80f));
        var ink = Mat(new Color(0.10f, 0.31f, 0.25f));
        Part(PrimitiveType.Cube, parent, "Catalyst foil pouch", new Vector3(0, 0.22f, 0), new Vector3(0.58f, 0.42f, 0.13f), wrapper);
        Part(PrimitiveType.Cube, parent, "Pouch front highlight", new Vector3(0, 0.22f, -0.069f), new Vector3(0.48f, 0.31f, 0.012f), wrapperLight);
        Part(PrimitiveType.Cube, parent, "Pouch top crimp", new Vector3(0, 0.45f, -0.002f), new Vector3(0.60f, 0.055f, 0.145f), seal);
        Part(PrimitiveType.Cube, parent, "Pouch bottom crimp", new Vector3(0, -0.005f, -0.002f), new Vector3(0.60f, 0.045f, 0.145f), seal);
        Part(PrimitiveType.Cube, parent, "Pouch left seam", new Vector3(-0.285f, 0.22f, -0.002f), new Vector3(0.035f, 0.40f, 0.145f), seal);
        Part(PrimitiveType.Cube, parent, "Pouch right seam", new Vector3(0.285f, 0.22f, -0.002f), new Vector3(0.035f, 0.40f, 0.145f), seal);
        Part(PrimitiveType.Cube, parent, "Pouch label", new Vector3(0, 0.23f, -0.079f), new Vector3(0.30f, 0.18f, 0.012f), seal);
        Part(PrimitiveType.Cube, parent, "Pouch label stripe", new Vector3(0, 0.27f, -0.088f), new Vector3(0.21f, 0.025f, 0.008f), ink);
        Part(PrimitiveType.Cube, parent, "Pouch label lower mark", new Vector3(0, 0.19f, -0.088f), new Vector3(0.13f, 0.018f, 0.008f), ink);
    }

    private static GameObject Part(PrimitiveType type, Transform parent, string name, Vector3 position, Vector3 scale, Material material)
    {
        var part = GameObject.CreatePrimitive(type);
        part.name = name;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.transform.localRotation = Quaternion.identity;
        part.transform.localScale = scale;
        var renderer = part.GetComponent<Renderer>();
        renderer.sharedMaterial = material;
        var collider = part.GetComponent<Collider>();
        if (collider != null) UnityEngine.Object.Destroy(collider);
        return part;
    }

    private static Material Mat(Color color)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard") ?? Shader.Find("Sprites/Default");
        var material = new Material(shader) { color = color };
        return material;
    }

    private static void DrawBottle(Color32[] p)
    {
        var outline = new Color32(18, 48, 61, 255);
        var glass = new Color32(55, 166, 211, 255);
        var shine = new Color32(190, 235, 244, 255);
        Rect(p, 41, 18, 87, 84, outline);
        Circle(p, 64, 78, 24, outline);
        Rect(p, 46, 22, 82, 80, glass);
        Circle(p, 64, 78, 18, glass);
        Rect(p, 55, 83, 73, 108, outline);
        Rect(p, 58, 86, 70, 107, new Color32(35, 103, 139, 255));
        Rect(p, 49, 105, 79, 119, outline);
        Rect(p, 52, 108, 76, 116, new Color32(211, 218, 220, 255));
        Rect(p, 48, 42, 80, 62, new Color32(226, 237, 226, 255));
        Rect(p, 52, 47, 76, 51, new Color32(26, 91, 116, 255));
        Rect(p, 52, 55, 70, 58, new Color32(26, 91, 116, 255));
        Rect(p, 46, 28, 51, 75, shine);
    }

    private static void DrawStack(Color32[] p)
    {
        var outline = new Color32(83, 69, 45, 255);
        Rect(p, 25, 36, 96, 56, outline);
        Rect(p, 31, 39, 91, 53, new Color32(164, 143, 98, 255));
        Rect(p, 29, 53, 101, 75, outline);
        Rect(p, 34, 56, 96, 71, new Color32(224, 210, 166, 255));
        Rect(p, 25, 72, 96, 94, outline);
        Rect(p, 30, 75, 91, 90, new Color32(236, 224, 184, 255));
        Rect(p, 37, 60, 91, 63, new Color32(250, 243, 218, 255));
        Rect(p, 42, 80, 86, 83, new Color32(196, 178, 132, 255));
        Rect(p, 30, 93, 92, 98, new Color32(196, 178, 132, 255));
    }

    private static void DrawPack(Color32[] p)
    {
        var outline = new Color32(22, 73, 55, 255);
        Rect(p, 25, 25, 103, 108, outline);
        Rect(p, 30, 30, 98, 103, new Color32(53, 157, 117, 255));
        Rect(p, 27, 91, 101, 105, new Color32(220, 226, 214, 255));
        Rect(p, 34, 35, 94, 40, new Color32(104, 193, 151, 255));
        Rect(p, 37, 48, 91, 84, outline);
        Rect(p, 40, 51, 88, 81, new Color32(226, 235, 222, 255));
        Rect(p, 46, 57, 82, 62, new Color32(53, 157, 117, 255));
        Rect(p, 46, 68, 76, 73, new Color32(53, 157, 117, 255));
        Rect(p, 30, 30, 35, 88, new Color32(112, 199, 160, 255));
    }

    private static void Rect(Color32[] p, int x0, int y0, int x1, int y1, Color32 c)
    {
        for (int y = Math.Max(0, y0); y < Math.Min(IconSize, y1); y++)
            for (int x = Math.Max(0, x0); x < Math.Min(IconSize, x1); x++) p[y * IconSize + x] = c;
    }

    private static void Circle(Color32[] p, int cx, int cy, int radius, Color32 c)
    {
        int r2 = radius * radius;
        for (int y = Math.Max(0, cy - radius); y <= Math.Min(IconSize - 1, cy + radius); y++)
            for (int x = Math.Max(0, cx - radius); x <= Math.Min(IconSize - 1, cx + radius); x++)
                if ((x - cx) * (x - cx) + (y - cy) * (y - cy) <= r2) p[y * IconSize + x] = c;
    }
}
