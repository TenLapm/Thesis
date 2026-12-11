using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

// Import settings for the interface kit (2026-12-11): the PNGs that Tools/blender/ui/render_ui.py
// renders into Resources/UI become sprites, and the frames get their nine-slice borders from
// slices.json, which the same script writes. So the borders live next to the models that decide
// them (kit.py SLICES), and a re-render needs no hand work in the inspector.
//
// No mipmaps (a HUD sprite is drawn near its own size) and no compression (block compression
// smeared the thin gold rims). Editor only; view work.
public class UiSpriteImport : AssetPostprocessor
{
    private const string Folder = "Assets/Resources/UI/";
    private const string SlicesFile = "Assets/Resources/UI/slices.json";

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(Folder) || !assetPath.EndsWith(".png")) return;
        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.filterMode = FilterMode.Bilinear;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.spritePixelsPerUnit = 100f;

        Vector4 border = Vector4.zero;
        if (Slices().TryGetValue(Path.GetFileNameWithoutExtension(assetPath), out Vector4 b)) border = b;
        importer.spriteBorder = border;
    }

    // slices.json: { "Panel": [l, b, r, t], ... } in pixels; the order Unity's spriteBorder takes.
    private static Dictionary<string, Vector4> Slices()
    {
        var slices = new Dictionary<string, Vector4>();
        if (!File.Exists(SlicesFile)) return slices;
        string text = File.ReadAllText(SlicesFile);
        foreach (Match m in Regex.Matches(text, "\"([A-Za-z0-9_]+)\"\\s*:\\s*\\[\\s*(\\d+)\\s*,\\s*(\\d+)\\s*,\\s*(\\d+)\\s*,\\s*(\\d+)\\s*\\]"))
        {
            slices[m.Groups[1].Value] = new Vector4(float.Parse(m.Groups[2].Value), float.Parse(m.Groups[3].Value),
                                                    float.Parse(m.Groups[4].Value), float.Parse(m.Groups[5].Value));
        }
        return slices;
    }
}
