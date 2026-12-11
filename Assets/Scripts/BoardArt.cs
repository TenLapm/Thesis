using System.Collections.Generic;
using UnityEngine;

// The board's models (2026-12-10): walls in three tiers, rocks, ore deposits, collectors and the
// keep, made in Blender by the scripts in Tools/blender/env (the tower-art skill; the design is
// Docs/superpowers/specs/2026-12-10-environment-art-design.md) and loaded from
// Resources/Environment/<name>. View only: what stands where is still the simulation's.
//
// The views drew these as cubes, a pivot at the cube's centre, sized by its scale, and the code
// that pops a wall in (WallSpawnAnimator) and shrinks it while it is chewed
// (PlayerBuilder.DrawChewProgress) works on that cube's scale and position. So a model goes in
// under a holder that stands exactly where the cube stood, with the cube's scale; the model,
// inside it, undoes that scale and sits on the holder's bottom. Every piece of code that moved or
// scaled the cube moves or scales the model the same way, unchanged.
//
// When a model is missing, Load returns null and the callers draw their cube as before.
public static class BoardArt
{
    // The models are made for a tile 2 units across (Tools/blender/common.py, TILE).
    private const float ModelTile = 2f;
    private static readonly Dictionary<string, GameObject> models = new Dictionary<string, GameObject>();

    public static GameObject Load(string name)
    {
        if (!models.TryGetValue(name, out GameObject prefab))
        {
            prefab = Resources.Load<GameObject>("Environment/" + name);
            models[name] = prefab;
        }
        return prefab;
    }

    // A holder at `centre` with the cube's `scale`, and the model inside it standing on the
    // holder's bottom face at its own size for a tile of `cell`, turned `yaw` degrees. Null when
    // the model is missing.
    public static GameObject Holder(string model, string name, Vector3 centre, Vector3 scale, float cell, float yaw = 0f)
    {
        GameObject prefab = Load(model);
        if (prefab == null) return null;
        var holder = new GameObject(name);
        holder.transform.position = centre;
        holder.transform.localScale = scale;
        GameObject instance = Object.Instantiate(prefab, holder.transform, false);
        instance.name = "Model";
        float size = cell / ModelTile;
        instance.transform.localScale = new Vector3(size / scale.x, size / scale.y, size / scale.z);
        instance.transform.localPosition = new Vector3(0f, -0.5f, 0f);
        instance.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        return holder;
    }

    // The same tile always gets the same rock and the same turn, so the board looks the same in
    // every session of a seed (and in a replay). A hash of the tile, not a random draw: the view
    // must not touch the simulation's random streams (I1).
    public static int TileHash(int x, int y)
    {
        unchecked
        {
            uint h = (uint)(x * 73856093) ^ (uint)(y * 19349663);
            h ^= h >> 13;
            h *= 0x5bd1e995;
            h ^= h >> 15;
            return (int)(h & 0x7fffffff);
        }
    }

    // A model's glowing pieces (Glow*): the ore of a deposit or a collector, the keep's heart.
    public static List<Renderer> Glows(GameObject root)
    {
        var list = new List<Renderer>();
        foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
            if (r.name.Contains("Glow")) list.Add(r);
        return list;
    }

    // Dims glowing pieces to grey and dark (an empty deposit), or gives them their own look back.
    public static void SetSpent(List<Renderer> glows, bool spent)
    {
        foreach (Renderer r in glows)
        {
            if (!spent)
            {
                r.SetPropertyBlock(null);
                continue;
            }
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", new Color(0.35f, 0.33f, 0.3f));
            block.SetColor("_EmissionColor", Color.black);
            r.SetPropertyBlock(block);
        }
    }

    // The keep, in place of the core's sphere: the sphere's renderer is switched off (its
    // collider and the PlayerCore on it stay) and the keep stands on the ground under it, its
    // own size whatever the sphere's scale.
    public static void DressCore(Transform core, float cell, float groundY)
    {
        if (core == null || core.Find("Keep") != null) return;
        GameObject prefab = Load("Keep");
        if (prefab == null) return;
        GameObject keep = Object.Instantiate(prefab, core, false);
        keep.name = "Keep";
        Vector3 s = core.lossyScale;
        float size = cell / ModelTile;
        keep.transform.localScale = new Vector3(size / s.x, size / s.y, size / s.z);
        keep.transform.position = new Vector3(core.position.x, groundY, core.position.z);
        keep.transform.rotation = Quaternion.identity;
        MeshRenderer sphere = core.GetComponent<MeshRenderer>();
        if (sphere != null) sphere.enabled = false;
        // The heart lights the yard round the keep (BoardLights, 2026-12-11).
        BoardLights.Point(keep.transform, BoardLights.Keep, 2f, 8f, cell * 1.3f);
    }
}
