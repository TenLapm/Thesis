using System.Collections.Generic;
using UnityEngine;

// The rocks of a map (WP-C4, GDD §3.2): fixed tiles that belong to the map and not to
// the player. To the simulation a rock is a static blocker, the 'X' of MapData, exactly
// like a collider on GridManager.unwalkableMask; SceneMapBuilder reads both. Nothing can
// be built on a rock, enemies on foot go round it, flyers pass over it.
//
// The layout is text, so it can be read, diffed and checked headless before anyone
// plays on it (`thesis ascii`, Tools/gdd/routetool): one line per row, the TOP row
// first, '.' open ground and 'X' rock, the orientation MapData.Rows and the ASCII test
// fixtures use. Spaces are ignored. It must have exactly as many rows and columns as
// the grid has tiles.
//
// Changing the layout changes the map, and with it every recorded session: export the
// maps again and record the pinned replays again.
public class RockLayout : MonoBehaviour
{
    public GridManager gridManager;

    [TextArea(12, 40)]
    public string rows = "";

    [Header("Look")]
    [Tooltip("Rocks should read as ground, not as something built: darker and duller than a wall.")]
    public Color rockColor = new Color(0.36f, 0.42f, 0.56f);
    [Tooltip("Height of a rock as a share of the tile's width.")]
    public float heightShare = 0.45f;

    private string[] parsed;

    // True when the layout marks tile (x, y) as rock. width and height are the grid's
    // size in tiles; a layout of another size is an authoring mistake and is reported
    // once, then treated as "no rocks" so the scene still starts.
    public bool IsRock(int x, int y, int width, int height)
    {
        string[] lines = Parse(width, height);
        return lines != null && lines[height - 1 - y][x] == 'X';
    }

    private string[] Parse(int width, int height)
    {
        if (parsed != null && parsed.Length == height) return parsed;

        var lines = new List<string>();
        foreach (string raw in (rows ?? "").Split('\n'))
        {
            string line = raw.Replace(" ", "").Replace("\t", "").Replace("\r", "");
            if (line.Length > 0) lines.Add(line);
        }
        if (lines.Count == 0) return null;

        if (lines.Count != height)
        {
            Debug.LogError("RockLayout: " + lines.Count + " rows, but the grid is " + height + " tiles high. No rocks are used.");
            return null;
        }
        for (int r = 0; r < lines.Count; r++)
        {
            if (lines[r].Length != width)
            {
                Debug.LogError("RockLayout: row " + r + " has " + lines[r].Length + " tiles, but the grid is " + width + " wide. No rocks are used.");
                return null;
            }
            foreach (char c in lines[r])
            {
                if (c != '.' && c != 'X')
                {
                    Debug.LogError("RockLayout: row " + r + " has '" + c + "'; only '.' and 'X' are allowed. No rocks are used.");
                    return null;
                }
            }
        }

        parsed = lines.ToArray();
        return parsed;
    }

    void OnValidate() { parsed = null; }

    // Draws the rocks. View only: the simulation has them from SceneMapBuilder.
    void Start()
    {
        if (gridManager == null) gridManager = GetComponent<GridManager>();
        if (gridManager == null || gridManager.grid == null) return;

        int width = gridManager.gridSizeX;
        int height = gridManager.gridSizeY;
        float cell = gridManager.nodeRadius * 2f;
        float tall = cell * heightShare;

        var block = new MaterialPropertyBlock();
        block.SetColor("_BaseColor", rockColor);

        // A generated map (SimHost.generateMap) has its rocks in the simulation's map, not in this text.
        SimHost host = SimHost.Find();
        Thesis.Sim.MapData generated = host != null && host.generateMap ? host.Map : null;

        // The ring nothing is built on: a faint line along its inner edge.
        if (generated != null && generated.BuildMargin > 0)
        {
            // The scene's own frame (GridBorder) was drawn for a board of one size; it is
            // moved onto the build border instead, so the bright line is where building ends.
            GameObject frame = GameObject.Find("GridBorder");
            LineRenderer ring = frame != null ? frame.GetComponent<LineRenderer>() : null;
            if (ring == null) ring = TowerView.Line(transform, "BuildBorder", new Color(1f, 1f, 1f, 0.28f), 0.12f, true);
            ring.useWorldSpace = true;
            ring.loop = true;
            float halfX = gridManager.gridWorldSize.x / 2f - generated.BuildMargin * cell;
            float halfZ = gridManager.gridWorldSize.y / 2f - generated.BuildMargin * cell;
            Vector3 c = gridManager.transform.position + Vector3.up * 0.08f;
            ring.positionCount = 4;
            ring.SetPositions(new[] { c + new Vector3(-halfX, 0f, -halfZ), c + new Vector3(halfX, 0f, -halfZ), c + new Vector3(halfX, 0f, halfZ), c + new Vector3(-halfX, 0f, halfZ) });
            // With the board's models, a darker ring and a low stone curb take the line's place;
            // with the tiled ground (GroundView, 2026-12-11) the road on that ring does, and the
            // strips would only cover it.
            if (BoardArt.Load("Ground_Meadow_0") != null) ring.enabled = false;
            else if (BoardArt.Load("Rock_0") != null)
            {
                DrawEdge(halfX, halfZ, cell);
                ring.enabled = false;
            }
        }

        rocks.Clear();
        var parent = new GameObject("Rocks").transform;
        parent.SetParent(transform, false);
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                if (generated != null ? generated.IsWalkable(x, y) : !IsRock(x, y, width, height)) continue;
                // A rock model (BoardArt, 2026-12-10): one of three, turned a quarter at a time,
                // both picked from the tile so a ridge does not repeat itself; the cube when the
                // models are missing.
                int hash = BoardArt.TileHash(x, y);
                GameObject art = BoardArt.Holder("Rock_" + (hash % 3), "Rock " + x + "," + y,
                                                 gridManager.grid[x, y].worldPosition + new Vector3(0f, tall / 2f, 0f),
                                                 new Vector3(cell, tall, cell), cell, 90f * ((hash / 3) % 4));
                if (art != null)
                {
                    art.transform.SetParent(parent, true);
                    rocks[x * height + y] = art;
                    rocksHeight = height;
                    continue;
                }
                GameObject rock = GameObject.CreatePrimitive(PrimitiveType.Cube);
                rock.name = "Rock " + x + "," + y;
                // No collider: a rock is a rule of the map, not a physics object, and the
                // ground under it must stay what the mouse ray hits.
                Destroy(rock.GetComponent<Collider>());
                TowerView.UseSolidMaterial(rock);
                rock.transform.SetParent(parent, false);
                rock.transform.position = gridManager.grid[x, y].worldPosition + new Vector3(0f, tall / 2f, 0f);
                rock.transform.localScale = new Vector3(cell, tall, cell);
                rock.GetComponent<MeshRenderer>().SetPropertyBlock(block);
                rocks[x * height + y] = rock;
                rocksHeight = height;
            }
        }

        if (generated != null) DrawDeposits(generated, cell);
    }

    // The rocks drawn, by tile, so a mountain enemies broke (SimConfig.RockHealth) can be taken
    // off the board, and put back when an Undo or a retry brings it back.
    private readonly System.Collections.Generic.Dictionary<int, GameObject> rocks = new System.Collections.Generic.Dictionary<int, GameObject>();
    private int rocksHeight;

    public void Sync(Thesis.Sim.SimGrid grid)
    {
        if (grid == null) return;
        foreach (var pair in rocks)
        {
            if (pair.Value == null) continue;
            bool standing = grid[pair.Key / rocksHeight, pair.Key % rocksHeight].IsRock;
            if (pair.Value.activeSelf != standing) pair.Value.SetActive(standing);
        }
    }

    // The ring nothing is built on (2026-12-10, the environment art): its ground a shade darker
    // than the board's, and a low stone curb along its inner edge, one stone a tile, so the edge
    // of where you may build reads as a thing on the board and not as a line drawn over it.
    // Plain shapes in the shared lit material: nothing here needs a model.
    private static readonly Color EdgeGround = new Color(0.07f, 0.085f, 0.125f);
    private static readonly Color CurbStone = new Color(0.36f, 0.38f, 0.44f);

    private void DrawEdge(float halfX, float halfZ, float cell)
    {
        var parent = new GameObject("Edge").transform;
        parent.SetParent(transform, false);
        Vector3 c = gridManager.transform.position;
        float outX = gridManager.gridWorldSize.x / 2f, outZ = gridManager.gridWorldSize.y / 2f;
        float band = outZ - halfZ;
        // four strips of darker ground, just above the board so they are drawn over it
        Slab(parent, c + new Vector3(0f, 0.01f, -(halfZ + band / 2f)), new Vector3(2f * outX, 0.02f, band), EdgeGround);
        Slab(parent, c + new Vector3(0f, 0.01f, halfZ + band / 2f), new Vector3(2f * outX, 0.02f, band), EdgeGround);
        Slab(parent, c + new Vector3(-(halfX + band / 2f), 0.01f, 0f), new Vector3(band, 0.02f, 2f * halfZ), EdgeGround);
        Slab(parent, c + new Vector3(halfX + band / 2f, 0.01f, 0f), new Vector3(band, 0.02f, 2f * halfZ), EdgeGround);
        // the curb: just outside the build border, so it never sits on a tile you can build on
        const float h = 0.12f, w = 0.24f;
        int alongX = Mathf.RoundToInt(2f * halfX / cell), alongZ = Mathf.RoundToInt(2f * halfZ / cell);
        for (int i = 0; i < alongX; i++)
        {
            float x = -halfX + (i + 0.5f) * cell;
            Slab(parent, c + new Vector3(x, h / 2f, -halfZ - w / 2f), new Vector3(cell * 0.94f, h, w), CurbStone);
            Slab(parent, c + new Vector3(x, h / 2f, halfZ + w / 2f), new Vector3(cell * 0.94f, h, w), CurbStone);
        }
        for (int i = 0; i < alongZ; i++)
        {
            float z = -halfZ + (i + 0.5f) * cell;
            Slab(parent, c + new Vector3(-halfX - w / 2f, h / 2f, z), new Vector3(w, h, cell * 0.94f), CurbStone);
            Slab(parent, c + new Vector3(halfX + w / 2f, h / 2f, z), new Vector3(w, h, cell * 0.94f), CurbStone);
        }
        foreach (float sx in new[] { -1f, 1f })    // a corner stone at each corner
            foreach (float sz in new[] { -1f, 1f })
                Slab(parent, c + new Vector3(sx * (halfX + w / 2f), h / 2f, sz * (halfZ + w / 2f)), new Vector3(w, h, w), CurbStone);
    }

    private static void Slab(Transform parent, Vector3 centre, Vector3 size, Color color)
    {
        GameObject slab = GameObject.CreatePrimitive(PrimitiveType.Cube);
        // No collider: the mouse ray must keep meeting the ground under it.
        Destroy(slab.GetComponent<Collider>());
        TowerView.UseSolidMaterial(slab);
        slab.transform.SetParent(parent, false);
        slab.transform.position = centre;
        slab.transform.localScale = size;
        var block = new MaterialPropertyBlock();
        block.SetColor("_BaseColor", color);
        slab.GetComponent<MeshRenderer>().SetPropertyBlock(block);
    }

    // The ore deposits (2026-10-14): a flat gold disc, wider the richer it is, with its
    // yield written beside it. View only; the simulation has them in the map.
    private void DrawDeposits(Thesis.Sim.MapData map, float cell)
    {
        var parent = new GameObject("Deposits").transform;
        parent.SetParent(transform, false);
        var gold = new MaterialPropertyBlock();
        gold.SetColor("_BaseColor", PlayerBuilder.CollectorColor);
        gold.SetColor("_EmissionColor", PlayerBuilder.CollectorColor * 1.2f);
        depositDiscs.Clear();
        depositGlows.Clear();
        depositSpent.Clear();
        depositLabels.Clear();
        depositLights.Clear();
        foreach (Thesis.Sim.Deposit d in map.Deposits)
        {
            Vector3 at = gridManager.grid[d.Tile.X, d.Tile.Y].worldPosition;
            // Gold crystals breaking through the ground (BoardArt, 2026-12-10), a little larger
            // the richer the deposit, as the disc was; the disc when the model is missing.
            GameObject model = BoardArt.Load("Deposit");
            if (model != null)
            {
                GameObject art = Instantiate(model, parent, false);
                art.name = "Deposit " + d.Tile.X + "," + d.Tile.Y;
                art.transform.position = at;
                art.transform.localScale = Vector3.one * (cell / 2f) * (0.85f + 0.06f * d.Yield);
                art.transform.rotation = Quaternion.Euler(0f, 40f * (BoardArt.TileHash(d.Tile.X, d.Tile.Y) % 9), 0f);
                depositDiscs.Add(art);
                depositGlows.Add(BoardArt.Glows(art));
                // The ore lights the ground round it while it lasts (BoardLights, 2026-12-11).
                depositLights.Add(BoardLights.Point(art.transform, BoardLights.Ore, 1f, DepositLightIntensity, cell * 0.5f));
                AddDepositLabel(d, at, cell, parent, new Color(1f, 0.86f, 0.42f));
                continue;
            }
            depositGlows.Add(null);
            depositLights.Add(null);
            GameObject disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            disc.name = "Deposit " + d.Tile.X + "," + d.Tile.Y;
            Destroy(disc.GetComponent<Collider>());
            TowerView.UseSolidMaterial(disc);
            disc.transform.SetParent(parent, false);
            float size = cell * (0.75f + 0.1f * d.Yield);
            disc.transform.position = at + new Vector3(0f, 0.04f, 0f);
            disc.transform.localScale = new Vector3(size, 0.06f, size);
            disc.GetComponent<MeshRenderer>().SetPropertyBlock(gold);
            depositDiscs.Add(disc);
            AddDepositLabel(d, at, cell, parent, new Color(0.12f, 0.08f, 0.02f));
        }
    }

    // The yield written on the deposit: dark on the gold disc, gold on the model's dark ground.
    private void AddDepositLabel(Thesis.Sim.Deposit d, Vector3 at, float cell, Transform parent, Color ink)
    {
        var label = new GameObject("Yield").AddComponent<TMPro.TextMeshPro>();
        label.transform.SetParent(parent, false);
        label.text = "+" + d.Yield;
        label.fontSize = 9f;
        label.fontStyle = TMPro.FontStyles.Bold;
        label.alignment = TMPro.TextAlignmentOptions.Center;
        label.color = ink;
        label.rectTransform.sizeDelta = new Vector2(cell * 1.4f, cell * 0.8f);
        label.transform.position = at + new Vector3(0f, 0.16f, 0f);
        label.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        depositLabels.Add(label);
    }

    // With SimConfig.DepositOre: each deposit's label says how much ore it has left, and an
    // empty one turns grey (2026-10-28).
    private readonly System.Collections.Generic.List<GameObject> depositDiscs = new System.Collections.Generic.List<GameObject>();
    // A deposit model's crystals (null for a disc), dimmed when it runs dry.
    private readonly System.Collections.Generic.List<System.Collections.Generic.List<Renderer>> depositGlows = new System.Collections.Generic.List<System.Collections.Generic.List<Renderer>>();
    // Each deposit model's light, off while it is dry (null for a disc).
    private readonly System.Collections.Generic.List<Light> depositLights = new System.Collections.Generic.List<Light>();
    private const float DepositLightIntensity = 3f;
    private readonly System.Collections.Generic.List<bool> depositSpent = new System.Collections.Generic.List<bool>();
    private readonly System.Collections.Generic.List<TMPro.TextMeshPro> depositLabels = new System.Collections.Generic.List<TMPro.TextMeshPro>();

    public void SyncDeposits(Thesis.Sim.Simulation sim, Thesis.Sim.SimState state, Thesis.Sim.MapData map)
    {
        if (sim == null || state == null || state.DepositLeft == null) return;
        for (int d = 0; d < depositLabels.Count && d < map.Deposits.Length; d++)
        {
            int left = sim.DepositLeft(state, d);
            string text = left > 0 ? "+" + map.Deposits[d].Yield + "\n<size=6>" + left + " left</size>" : "empty";
            if (depositLabels[d].text != text) depositLabels[d].text = text;
            if (depositGlows[d] != null)
            {
                while (depositSpent.Count <= d) depositSpent.Add(false);
                if (depositSpent[d] != (left <= 0)) BoardArt.SetSpent(depositGlows[d], left <= 0);
                if (depositLights[d] != null && depositLights[d].enabled != (left > 0)) depositLights[d].enabled = left > 0;
                depositSpent[d] = left <= 0;
                continue;
            }
            var block = new MaterialPropertyBlock();
            Color c = left > 0 ? PlayerBuilder.CollectorColor : new Color(0.35f, 0.33f, 0.3f);
            block.SetColor("_BaseColor", c);
            block.SetColor("_EmissionColor", left > 0 ? c * 1.2f : Color.black);
            depositDiscs[d].GetComponent<MeshRenderer>().SetPropertyBlock(block);
        }
    }
}
