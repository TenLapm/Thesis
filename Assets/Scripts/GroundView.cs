using System.Collections.Generic;
using Thesis.Core;
using Thesis.Sim;
using Thesis.View;
using UnityEngine;
using UnityEngine.Rendering;

// The board's ground as tiles (2026-12-11; Docs/superpowers/specs/2026-12-11-daylight-ground-ui-design.md
// §3). The student: "tile should be visible, we're making a tile based game", with zones that match
// the gameplay and are as random as the map. Every tile gets one slab model (Tools/blender/env/ground.py)
// chosen by GroundZones from what the map holds: the road on the ring nothing is built on, a quarry
// round each deposit (more gold the richer the ore), scree at every ridge's foot, a yard round the
// keep, scorched ground at this wave's entries, and fields of grass, dry grass and dirt in between.
// The seam between two slabs is the grid, so no lines are drawn over the board.
//
// View only. The zones come from the map, the core's tile and the shown plan; nothing here goes back
// into the game, and the variety comes from a hash of the seed, never the simulation's random
// streams (I1). The mouse still meets the scene's ground plane, whose renderer is switched off.
//
// The slabs are merged into one mesh per material per block of tiles, so a 48 x 48 board is a few
// hundred draw calls at most, and moving the core or the entries rebuilds only the blocks that changed.
// Without a generated map (the benchmark scenes, the session start screen) or without the models,
// nothing happens and the old ground shows.
public class GroundView : MonoBehaviour
{
    // A block of tiles merged into one set of meshes: small enough that a rebuild is cheap, large
    // enough that the board is not thousands of objects.
    private const int Block = 12;
    // How far the grass and trees beyond the board reach, in tiles: past the edge of the view at
    // the game camera's zoom (the board sits left of the screen's middle), so it does not float in
    // the haze.
    private const int BeyondTiles = 40;
    // The grass sheet reaches further than the trees: at 21:9 (2560 x 1080) the camera sees past
    // 40 tiles to the side, and a sheet costs nothing more for being larger (2026-12-11).
    private const int GrassTiles = 80;
    // The models are made for a tile 2 units across (Tools/blender/common.py, TILE).
    private const float ModelTile = 2f;

    private static readonly string[] FieldNames = { "Meadow", "DryGrass", "Dirt" };
    private static readonly string[] Details = { "Tuft", "Pebbles", "Flowers" };

    [Tooltip("The ground the mouse ray meets. Its renderer is switched off when the tiles are laid; " +
             "found by the name 'Plane' when left empty.")]
    public Renderer groundPlane;

    [Tooltip("Lay only meadow grass, with scree by the rocks (the student, 2026-12-11: the dry-grass and " +
             "dirt fields, the road, the quarries, the yard and the scorch made the board too busy). " +
             "Off: every zone of GroundZones gets its own slab, as before.")]
    public bool grassAndRockOnly = true;

    public bool HasModels { get; private set; }

    // The entries (indices into MapData.Spawns) the shown wave comes from: BoardLights lights them.
    public IReadOnlyList<int> ScorchedSpawns { get { return scorched; } }

    private GridManager grid;
    private SimHost host;
    private MapData map;
    private ulong seed;
    private float cell;
    private GroundZone[] zones;
    private readonly List<int> scorched = new List<int>();
    private readonly Dictionary<int, GameObject> blocks = new Dictionary<int, GameObject>();
    private readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
    private readonly Dictionary<string, List<Part>> parts = new Dictionary<string, List<Part>>();
    private Transform blockRoot;
    private ulong drawn;

    // One sub-mesh of a model, where it sits in the model, and the material it wears.
    private struct Part
    {
        public Mesh Mesh;
        public int SubMesh;
        public string Material;
        public Matrix4x4 Local;
    }

    void Start()
    {
        host = SimHost.Find();
        map = host != null && host.generateMap ? host.Map : null;
        grid = FindObjectOfType<GridManager>();
        if (map == null || grid == null || grid.grid == null || BoardArt.Load("Ground_Meadow_0") == null) return;

        HasModels = true;
        seed = host.Seed;
        cell = grid.nodeRadius * 2f;
        if (groundPlane == null)
        {
            GameObject plane = GameObject.Find("Plane");
            if (plane != null) groundPlane = plane.GetComponent<Renderer>();
        }
        if (groundPlane != null) groundPlane.enabled = false;

        blockRoot = new GameObject("Ground").transform;
        blockRoot.SetParent(transform, false);
        zones = new GroundZone[map.Width * map.Height];
        Refresh(true);
        LayBeyond();
    }

    void Update()
    {
        if (HasModels) Refresh(false);
    }

    // Rebuilds the blocks whose zones changed since the last look: the yard follows the core, the
    // scorch follows the shown wave's entries. Everything else on the board never changes.
    private void Refresh(bool all)
    {
        SimState state = host.State;
        bool inWave = state.Phase == SimPhase.Spawning || state.Phase == SimPhase.Resolving;
        WavePlan plan = inWave ? state.CurrentPlan : state.NextPlan;
        scorched.Clear();
        if (plan != null && plan.Groups != null)
            foreach (AgentGroup g in plan.Groups)
                if (!scorched.Contains(g.SpawnIndex)) scorched.Add(g.SpawnIndex);
        scorched.Sort();

        var h = new Fnv1a64();
        h.Add(state.Core.X);
        h.Add(state.Core.Y);
        for (int i = 0; i < scorched.Count; i++) h.Add(scorched[i]);
        if (!all && h.Value == drawn) return;
        drawn = h.Value;

        var dirty = new HashSet<int>();
        for (int x = 0; x < map.Width; x++)
        {
            for (int y = 0; y < map.Height; y++)
            {
                GroundZone z = GroundZones.ZoneOf(map, new TileCoord(x, y), state.Core, scorched);
                int i = x * map.Height + y;
                if (!all && zones[i] == z) continue;
                zones[i] = z;
                dirty.Add(BlockOf(x, y));
            }
        }
        foreach (int b in dirty) BuildBlock(b);
    }

    private int BlockOf(int x, int y) { return (x / Block) * 1000 + y / Block; }

    private void BuildBlock(int b)
    {
        // A block's merged meshes are its own: destroying the object does not free them, so they go
        // with it (review 2026-12-11: every rebuild between waves leaked a block's meshes).
        if (blocks.TryGetValue(b, out GameObject old) && old != null)
        {
            foreach (MeshFilter f in old.GetComponentsInChildren<MeshFilter>()) if (f.sharedMesh != null) Destroy(f.sharedMesh);
            Destroy(old);
        }
        int bx = b / 1000, by = b % 1000;
        var batch = new Dictionary<string, List<CombineInstance>>();
        for (int x = bx * Block; x < Mathf.Min(map.Width, (bx + 1) * Block); x++)
        {
            for (int y = by * Block; y < Mathf.Min(map.Height, (by + 1) * Block); y++)
            {
                var t = new TileCoord(x, y);
                int hash = BoardArt.TileHash(x, y);
                Vector3 centre = grid.grid[x, y].worldPosition;
                // a quarter turn from the tile, so neighbours with the same variant still differ
                Add(batch, SlabOf(t, zones[x * map.Height + y]), centre, 90f * ((hash >> 4) & 3));
                if (zones[x * map.Height + y] == GroundZone.Field && GroundZones.Variant(seed, t, 5) == 0)
                {
                    var jitter = new Vector3(((hash >> 8) % 100 / 100f - 0.5f) * cell * 0.5f, 0f,
                                             ((hash >> 16) % 100 / 100f - 0.5f) * cell * 0.5f);
                    Add(batch, "Ground_Detail_" + Details[hash % Details.Length], centre + jitter, (hash >> 6) % 360);
                }
            }
        }
        var root = new GameObject("Block " + bx + "," + by);
        root.transform.SetParent(blockRoot, false);
        Emit(root.transform, batch);
        blocks[b] = root;
    }

    private string SlabOf(TileCoord t, GroundZone zone)
    {
        int v = GroundZones.Variant(seed, t, 3);
        // The zones are still worked out (BoardLights and the tests use them); only their look is plain.
        if (grassAndRockOnly)
            return zone == GroundZone.Scree ? "Ground_Scree_" + v : "Ground_Meadow_" + GroundZones.Variant(seed, t, 4);
        switch (zone)
        {
            case GroundZone.EdgeRoad: return "Ground_Road_" + v;
            case GroundZone.EntryScorch: return "Ground_Scorch_" + v;
            case GroundZone.Quarry:
                return "Ground_Quarry" + Mathf.Clamp(GroundZones.QuarryYield(map, t), 2, 4) + "_" + v;
            case GroundZone.Scree: return "Ground_Scree_" + v;
            case GroundZone.CoreYard: return "Ground_Yard_" + v;
            default:
                return "Ground_" + FieldNames[(int)GroundZones.FieldOf(seed, t)] + "_" + GroundZones.Variant(seed, t, 4);
        }
    }

    // The world beyond the board: one sheet of grass a slab's depth below the board, so the board
    // reads as a low plateau with its edge showing, and trees and boulders on it, never on the two
    // tiles next to the board so nothing stands in front of its edge. Under the board, a sheet of
    // dark earth, which is what the seams between the slabs show (without it they showed the sky).
    private void LayBeyond()
    {
        var root = new GameObject("Beyond");
        root.transform.SetParent(transform, false);
        Vector3 origin = grid.grid[0, 0].worldPosition;
        Vector3 middle = (grid.grid[0, 0].worldPosition + grid.grid[map.Width - 1, map.Height - 1].worldPosition) / 2f;
        const float slab = 0.15f; // the slab's depth, Tools/blender/env/ground.py THICK

        PartsOf("Beyond_Grass");  // its materials: M_g_beyond_0 is the grass beyond
        PartsOf("Ground_Meadow_0");
        Sheet(root.transform, "Grass", materials["M_g_beyond_0"], Color.clear,
              middle + Vector3.down * slab, (map.Width + 2 * GrassTiles) * cell, (map.Height + 2 * GrassTiles) * cell);
        Sheet(root.transform, "Earth", materials["M_g_edge_side_0"], new Color(0.25f, 0.2f, 0.16f),
              middle + Vector3.down * 0.06f, map.Width * cell, map.Height * cell);

        var batch = new Dictionary<string, List<CombineInstance>>();
        for (int x = -BeyondTiles; x < map.Width + BeyondTiles; x++)
        {
            for (int y = -BeyondTiles; y < map.Height + BeyondTiles; y++)
            {
                int away = Mathf.Max(Mathf.Max(-x, x - map.Width + 1), Mathf.Max(-y, y - map.Height + 1));
                if (away < 3) continue;
                Vector3 at = origin + new Vector3(x * cell, -slab, y * cell);
                int hash = BoardArt.TileHash(x + 5003, y + 7919);
                if (hash % 9 == 0) Add(batch, "Beyond_Tree_" + (hash / 9) % 3, at, (hash >> 5) % 360);
                else if (hash % 23 == 1) Add(batch, "Beyond_Rock_" + (hash / 23) % 2, at, (hash >> 5) % 360);
            }
        }
        Emit(root.transform, batch);
    }

    // A flat box with its top at `top`: the grass beyond, or the earth under the board.
    private static void Sheet(Transform parent, string name, Material look, Color tint, Vector3 top, float sizeX, float sizeZ)
    {
        GameObject sheet = GameObject.CreatePrimitive(PrimitiveType.Cube);
        sheet.name = name;
        Destroy(sheet.GetComponent<Collider>()); // the mouse ray keeps meeting the scene's ground plane
        sheet.transform.SetParent(parent, false);
        sheet.transform.position = top + Vector3.down * 0.05f;
        sheet.transform.localScale = new Vector3(sizeX, 0.1f, sizeZ);
        var r = sheet.GetComponent<MeshRenderer>();
        r.sharedMaterial = look;
        if (tint.a > 0f)
        {
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", tint);
            r.SetPropertyBlock(block);
        }
    }

    private void Add(Dictionary<string, List<CombineInstance>> batch, string model, Vector3 at, float yaw)
    {
        List<Part> list = PartsOf(model);
        if (list == null) return;
        Matrix4x4 place = Matrix4x4.TRS(at, Quaternion.Euler(0f, yaw, 0f), Vector3.one * (cell / ModelTile));
        foreach (Part p in list)
        {
            if (!batch.TryGetValue(p.Material, out List<CombineInstance> into))
                batch[p.Material] = into = new List<CombineInstance>();
            into.Add(new CombineInstance { mesh = p.Mesh, subMeshIndex = p.SubMesh, transform = place * p.Local });
        }
    }

    // One object per material: the slabs of every file share their materials by name (each FBX
    // carries its own copy of M_g_meadow_0 and the rest), so the first copy met is used for all.
    private void Emit(Transform parent, Dictionary<string, List<CombineInstance>> batch)
    {
        foreach (var pair in batch)
        {
            var mesh = new Mesh { name = pair.Key, indexFormat = IndexFormat.UInt32 };
            mesh.CombineMeshes(pair.Value.ToArray(), true, true);
            mesh.UploadMeshData(true);   // nothing reads the merged mesh back: drop its CPU copy
            var go = new GameObject(pair.Key);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = materials[pair.Key];
            r.shadowCastingMode = ShadowCastingMode.On;
            r.receiveShadows = true;
        }
    }

    private List<Part> PartsOf(string model)
    {
        if (parts.TryGetValue(model, out List<Part> list)) return list;
        GameObject prefab = BoardArt.Load(model);
        if (prefab == null) { parts[model] = null; return null; }
        list = new List<Part>();
        Matrix4x4 toRoot = prefab.transform.worldToLocalMatrix;
        foreach (MeshFilter f in prefab.GetComponentsInChildren<MeshFilter>(true))
        {
            var r = f.GetComponent<MeshRenderer>();
            if (f.sharedMesh == null || r == null) continue;
            Material[] mats = r.sharedMaterials;
            for (int s = 0; s < f.sharedMesh.subMeshCount && s < mats.Length; s++)
            {
                if (mats[s] == null) continue;
                if (!materials.ContainsKey(mats[s].name)) materials[mats[s].name] = mats[s];
                list.Add(new Part { Mesh = f.sharedMesh, SubMesh = s, Material = mats[s].name, Local = toRoot * f.transform.localToWorldMatrix });
            }
        }
        parts[model] = list;
        return list;
    }
}
