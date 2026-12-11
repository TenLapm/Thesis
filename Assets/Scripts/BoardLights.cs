using UnityEngine;

// The board's small lights (2026-12-11; Docs/superpowers/specs/2026-12-11-daylight-ground-ui-design.md
// §4). In daylight a glowing piece only looks lit if it lights what is round it, so the fire, ice
// and crystal towers, the pylon, the keep, the ore and this wave's entries each carry a point light
// of their own colour. This is the one place they are made, so they are all made the same way: no
// shadows (a few dozen shadowed point lights would cost far more than the board), and per pixel
// (URP Forward+ in PC_Renderer, so a light's count does not depend on the object it falls on).
// View only.
public static class BoardLights
{
    // The models are made for a tile 2 units across, and so are these ranges.
    private const float Tile = 2f;

    // A light `height` units above `parent`'s origin, reaching `rangeTiles` tiles round it.
    public static Light Point(Transform parent, Color color, float rangeTiles, float intensity, float height = 1.2f)
    {
        var go = new GameObject("Light");
        go.transform.SetParent(parent, false);
        go.transform.position = parent.position + Vector3.up * height;
        var light = go.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = color;
        // the reach on the ground, plus the height it shines down from
        light.range = (rangeTiles + 0.5f) * Tile + height;
        light.intensity = intensity;
        light.shadows = LightShadows.None;
        light.renderMode = LightRenderMode.ForcePixel;
        return light;
    }

    // The colours, one per glowing piece (the tower colours of TowerView.ColorOfTower and the
    // board's gold and fire).
    public static readonly Color Brazier = Hex(0xFF8C1A);
    public static readonly Color Frost = Hex(0x59BFFF);
    public static readonly Color Shard = Hex(0x1AE6CC);
    public static readonly Color Pylon = Hex(0x8CFF40);
    public static readonly Color Keep = Hex(0xFFD27A);
    public static readonly Color Ore = Hex(0xF5C842);
    public static readonly Color Ember = Hex(0xFF6A10);

    // A tower's own light, or false for a tower that does not glow (stone, timber and iron).
    public static bool OfTower(string towerId, out Color color, out float rangeTiles)
    {
        rangeTiles = 1.5f;
        switch (towerId)
        {
            case "brazier": color = Brazier; return true;
            case "frost": color = Frost; return true;
            case "shard": color = Shard; return true;
            case "pylon": color = Pylon; rangeTiles = 1f; return true;
            default: color = Color.black; return false;
        }
    }

    private static Color Hex(int rgb)
    {
        return new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f);
    }
}
