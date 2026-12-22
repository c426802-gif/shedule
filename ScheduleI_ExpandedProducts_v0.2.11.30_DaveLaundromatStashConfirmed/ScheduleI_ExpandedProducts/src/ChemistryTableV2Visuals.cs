using UnityEngine;

namespace ExpandedProducts;

/// <summary>Custom V2 exterior; the cloned native ChemistryStation component remains untouched.</summary>
internal static class ChemistryTableV2Visuals
{
    /// <summary>Creates the standalone model supplied to FurnitureCreator. No game prefab is read or cloned.</summary>
    public static GameObject CreateStandaloneModel()
    {
        var root = new GameObject("ExpandedProducts_ChemistrySetV2_StandaloneModel");
        BuildWorkbench(root.transform, new Vector3(0f, 0.525f, 0f), new Vector3(1.85f, 1.05f, 0.95f));
        var bounds = root.AddComponent<BoxCollider>();
        bounds.center = new Vector3(0f, 0.67f, 0f);
        bounds.size = new Vector3(1.95f, 1.34f, 1.02f);
        return root;
    }

    private static void BuildWorkbench(Transform parent, Vector3 center, Vector3 size)
    {
        float w = size.x, h = size.y, d = size.z;
        float bottom = -h * 0.5f, bodyH = h * 0.48f, topY = bottom + bodyH;
        float topT = Mathf.Max(0.045f, h * 0.055f), bodyW = w * 0.91f, bodyD = d * 0.84f;
        var graphite = Mat(new Color(0.075f, 0.095f, 0.115f));
        var dark = Mat(new Color(0.035f, 0.045f, 0.055f));
        var teal = Mat(new Color(0.035f, 0.34f, 0.36f));
        var steel = Mat(new Color(0.66f, 0.72f, 0.74f));
        var bright = Mat(new Color(0.83f, 0.87f, 0.87f));
        var glass = Mat(new Color(0.42f, 0.73f, 0.78f, 0.72f));
        var amber = Mat(new Color(0.95f, 0.57f, 0.12f));
        var black = Mat(new Color(0.012f, 0.016f, 0.02f));

        Part(parent, "V2 cabinet", center + new Vector3(0, bottom + bodyH * 0.5f, 0), new Vector3(bodyW, bodyH, bodyD), graphite);
        Part(parent, "V2 stainless worktop", center + new Vector3(0, topY + topT * 0.5f, 0), new Vector3(w, topT, d), bright);
        Part(parent, "V2 front fascia", center + new Vector3(0, bottom + bodyH * 0.48f, -bodyD * 0.505f), new Vector3(bodyW * 0.92f, bodyH * 0.82f, 0.025f), teal);
        float doorW = bodyW * 0.42f, doorH = bodyH * 0.66f, doorY = bottom + bodyH * 0.48f;
        for (int side = -1; side <= 1; side += 2)
        {
            float x = side * bodyW * 0.225f;
            Part(parent, "V2 cabinet door", center + new Vector3(x, doorY, -bodyD * 0.525f), new Vector3(doorW, doorH, 0.028f), graphite);
            Part(parent, "V2 door handle", center + new Vector3(x + side * doorW * 0.34f, doorY, -bodyD * 0.55f), new Vector3(0.018f, doorH * 0.36f, 0.035f), steel);
        }
        Part(parent, "V2 toe kick", center + new Vector3(0, bottom + bodyH * 0.045f, -bodyD * 0.49f), new Vector3(bodyW * 0.9f, bodyH * 0.09f, 0.045f), dark);
        for (int x = -1; x <= 1; x += 2) for (int z = -1; z <= 1; z += 2)
            Part(parent, "V2 adjustable foot", center + new Vector3(x * bodyW * 0.42f, bottom + 0.025f, z * bodyD * 0.39f), new Vector3(0.075f, 0.05f, 0.075f), black);

        float shieldH = h * 0.31f, rearZ = d * 0.39f;
        Part(parent, "V2 rear splash panel", center + new Vector3(0, topY + shieldH * 0.5f, rearZ), new Vector3(w * 0.92f, shieldH, 0.045f), graphite);
        Part(parent, "V2 safety glass", center + new Vector3(0, topY + shieldH * 0.52f, rearZ - 0.035f), new Vector3(w * 0.82f, shieldH * 0.78f, 0.018f), glass);
        Part(parent, "V2 top rail", center + new Vector3(0, topY + shieldH * 0.94f, rearZ), new Vector3(w * 0.9f, 0.035f, 0.07f), steel);

        // Visible glassware and reagent holders are part of the V2 silhouette;
        // the native game still owns all actual chemistry interactions.
        Part(PrimitiveType.Cylinder, parent, "V2 glass vessel", center + new Vector3(-w * 0.24f, topY + 0.19f, -d * 0.08f), new Vector3(0.20f, 0.34f, 0.20f), glass, new Vector3(0, 0, 0));
        Part(PrimitiveType.Cylinder, parent, "V2 flask neck", center + new Vector3(-w * 0.24f, topY + 0.39f, -d * 0.08f), new Vector3(0.075f, 0.12f, 0.075f), steel, Vector3.zero);
        Part(PrimitiveType.Cube, parent, "V2 reagent rack", center + new Vector3(w * 0.20f, topY + 0.11f, d * 0.10f), new Vector3(w * 0.25f, 0.06f, d * 0.20f), dark, Vector3.zero);

        float panelZ = -d * 0.5f - 0.018f, panelY = topY + topT + h * 0.07f;
        Part(parent, "V2 control housing", center + new Vector3(w * 0.31f, panelY, panelZ), new Vector3(w * 0.25f, h * 0.18f, 0.055f), dark);
        Part(parent, "V2 control display", center + new Vector3(w * 0.31f, panelY + h * 0.015f, panelZ - 0.031f), new Vector3(w * 0.15f, h * 0.085f, 0.012f), teal);
        for (int i = 0; i < 2; i++)
        {
            float x = w * (0.25f + i * 0.12f);
            Part(PrimitiveType.Cylinder, parent, "V2 control dial", center + new Vector3(x, panelY - h * 0.052f, panelZ - 0.035f), new Vector3(0.055f, 0.025f, 0.055f), steel, new Vector3(90, 0, 0));
        }
        Part(parent, "V2 status light", center + new Vector3(-w * 0.36f, topY + topT + h * 0.04f, -d * 0.22f), new Vector3(0.055f, 0.055f, 0.055f), amber);
        Part(parent, "V2 upper equipment rail", center + new Vector3(0, topY + shieldH + h * 0.025f, rearZ), new Vector3(w * 0.72f, 0.035f, 0.045f), steel);
    }

    private static GameObject Part(Transform parent, string name, Vector3 pos, Vector3 scale, Material material)
        => Part(PrimitiveType.Cube, parent, name, pos, scale, material, Vector3.zero);

    private static GameObject Part(PrimitiveType primitive, Transform parent, string name, Vector3 pos, Vector3 scale, Material material, Vector3 rotation)
    {
        var part = GameObject.CreatePrimitive(primitive);
        part.name = name; part.transform.SetParent(parent, false); part.transform.localPosition = pos;
        part.transform.localRotation = Quaternion.Euler(rotation); part.transform.localScale = scale;
        var renderer = part.GetComponent<Renderer>(); if (renderer != null) renderer.sharedMaterial = material;
        var collider = part.GetComponent<Collider>(); if (collider != null) UnityEngine.Object.Destroy(collider);
        return part;
    }

    private static Material Mat(Color color)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard") ?? Shader.Find("Sprites/Default");
        var material = new Material(shader); material.color = color; return material;
    }
}
