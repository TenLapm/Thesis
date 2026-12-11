using System.Collections.Generic;
using Thesis.Sim;
using UnityEngine;

// The look of one tower: a body, a turret that turns towards what it shot at, its level and
// a dot for each piece of gear.
//
// The body is the tower's model (2026-12-10): one per tower, made in Blender by the scripts in
// Tools/blender (the tower-art skill) and loaded from Resources/Towers/Tower_<id>. A model has
// a Base, a Turret (on the turning axis, at the height shots leave from, facing +Z), a
// LevelRing round its plinth that takes the level's colour, pieces named L2_* and L3_* that
// appear from that level, and Glow* pieces that dim while the tower has no power. When a model
// is missing, the tower is drawn from primitives as before.
//
// Everything here is drawn after the fact. The simulation resolves a shot in the tick
// it is fired (I12: an instant hit, never a flying projectile), raises TowerFired once
// per bolt, and PlayerBuilder passes each on to Fire, which only shows a line for a
// moment.
public class TowerView : MonoBehaviour
{
    public int TowerId { get; private set; } = -1;

    private const float ShotSeconds = 0.09f;
    private const int MaxBolts = 4;

    private Transform turret;
    private readonly List<LineRenderer> shots = new List<LineRenderer>();
    private LineRenderer splash;
    private float shotUntil;
    private int shotFrame = -1;
    private int boltsThisFrame;
    private float cell;
    private Color color;
    private Transform marks;
    private bool billboard;
    private static Material lineMaterial;

    // The model's parts, when the tower has a model (see the top of the file).
    private Transform model;
    private Renderer levelRing;
    private readonly List<GameObject> level2Pieces = new List<GameObject>();
    private readonly List<GameObject> level3Pieces = new List<GameObject>();
    private readonly List<Renderer> glows = new List<Renderer>();
    private Light glowLight;
    private const float TowerLightIntensity = 8f;   // tuned by render: under 6 it hardly showed in daylight
    // A thin lime ring round a powered tower's foot (2026-12-11): which towers have power, seen at
    // a glance; the red ring (noPower) still marks the ones without.
    private LineRenderer powerRing;
    private int glowState = -1;   // -1 not set yet, 0 dimmed, 1 lit

    // The models are made for a tile 2 units across (Tools/blender/common.py, TILE).
    private const float ModelTile = 2f;
    private static readonly Dictionary<string, GameObject> models = new Dictionary<string, GameObject>();

    private static readonly Color[] GearColors =
    {
        new Color(0.55f, 0.9f, 1f),   // scope
        new Color(1f, 0.85f, 0.3f),   // whetstone
        new Color(0.7f, 0.6f, 1f),    // sky-sight
        new Color(1f, 0.5f, 0.2f),    // powder
        new Color(0.6f, 0.8f, 1f),    // chill
    };

    public static Color ColorOf(DamageType type)
    {
        switch (type)
        {
            case DamageType.Fire: return new Color(1f, 0.45f, 0.1f);
            case DamageType.Frost: return new Color(0.3f, 0.8f, 1f);
            default: return new Color(0.88f, 0.9f, 0.95f);
        }
    }

    // One colour per tower type (2026-10-24: the damage type's colour made three towers
    // look alike). Picked far apart in hue and brightness; the ore's gold is left to the
    // collectors.
    public static Color ColorOfTower(TowerDef def)
    {
        switch (def.Id)
        {
            case "archer": return new Color(0.96f, 0.96f, 0.96f);   // white
            case "ballista": return new Color(0.62f, 0.42f, 0.24f); // brown
            case "cannon": return new Color(1f, 0.22f, 0.18f);      // red
            case "brazier": return new Color(1f, 0.55f, 0.05f);     // orange
            case "frost": return new Color(0.35f, 0.75f, 1f);       // sky blue
            case "sniper": return new Color(0.62f, 0.3f, 1f);       // violet
            case "shard": return new Color(0.1f, 0.9f, 0.8f);       // teal
            case "flak": return new Color(1f, 0.35f, 0.7f);         // pink
            case "pylon": return new Color(0.55f, 1f, 0.25f);       // lime
            default: return ColorOf(def.DamageType);
        }
    }

    public static Color ColorOfGear(int index) { return GearColors[Mathf.Abs(index) % GearColors.Length]; }

    public static string LevelName(int level) { return level >= 3 ? "EPIC" : level == 2 ? "RARE" : "COMMON"; }

    public static Color ColorOfLevel(int level)
    {
        return level >= 3 ? new Color(0.85f, 0.5f, 1f) : level == 2 ? new Color(0.4f, 0.7f, 1f) : new Color(0.8f, 0.82f, 0.86f);
    }

    // A shared unlit material for every line the views draw (shots, rings, routes).
    public static Material LineMaterial()
    {
        if (lineMaterial == null)
        {
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Unlit");
            lineMaterial = new Material(shader);
        }
        return lineMaterial;
    }

    // A flat figure that stands upright and faces the camera (the tilted trial scene):
    // a body and a head in the colour of the damage type, on a frame in the colour of
    // the level, with the tower's first letters. A placeholder for a drawn character.
    public static GameObject Figure(TowerDef def, int level, float cell, float alpha = 1f)
    {
        var root = new GameObject("Figure");
        root.AddComponent<Billboard>();
        Color color = ColorOfTower(def);
        Color frame = ColorOfLevel(level);
        color.a = frame.a = alpha;
        Color dark = new Color(0.05f, 0.07f, 0.11f, alpha);

        float w = cell * 1.5f, h = cell * 2.3f;
        Flat(root.transform, new Vector3(0f, h * 0.5f, 0f), new Vector3(w, h, 1f), frame, 0);
        Flat(root.transform, new Vector3(0f, h * 0.5f, 0f), new Vector3(w * 0.9f, h * 0.93f, 1f), dark, 1);
        Flat(root.transform, new Vector3(0f, h * 0.36f, 0f), new Vector3(w * 0.6f, h * 0.5f, 1f), color, 2);
        Flat(root.transform, new Vector3(0f, h * 0.76f, 0f), new Vector3(w * 0.36f, w * 0.36f, 1f), color, 2);

        var text = new GameObject("Name").AddComponent<TMPro.TextMeshPro>();
        text.transform.SetParent(root.transform, false);
        text.transform.localPosition = new Vector3(0f, h * 0.34f, -0.02f);
        text.rectTransform.sizeDelta = new Vector2(w, h * 0.4f);
        text.text = def.Id.Length <= 2 ? def.Id.ToUpperInvariant() : def.Id.Substring(0, 2).ToUpperInvariant();
        text.fontSize = cell * 5.5f;
        text.fontStyle = TMPro.FontStyles.Bold;
        text.alignment = TMPro.TextAlignmentOptions.Center;
        text.color = dark;
        text.sortingOrder = 3;
        return root;
    }

    private static void Flat(Transform parent, Vector3 at, Vector3 scale, Color color, int order)
    {
        GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Destroy(quad.GetComponent<Collider>());
        quad.transform.SetParent(parent, false);
        quad.transform.localPosition = at + new Vector3(0f, 0f, -0.004f * order);
        quad.transform.localScale = scale;
        MeshRenderer renderer = quad.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = LineMaterial();
        renderer.sortingOrder = order;
        var block = new MaterialPropertyBlock();
        block.SetColor("_Color", color);
        renderer.SetPropertyBlock(block);
    }

    public static TowerView Create(TowerState tower, Vector3 tileCentre, float cell, bool billboard = false)
    {
        Color color = ColorOfTower(tower.Def);
        var root = new GameObject("Tower " + tower.Id + " " + tower.Def.Id);
        root.transform.position = tileCentre;
        var view = root.AddComponent<TowerView>();
        view.TowerId = tower.Id;
        view.cell = cell;
        view.color = color;

        if (billboard)
        {
            // A low base on the tile, and the figure standing on it.
            Part(PrimitiveType.Cylinder, root.transform, new Vector3(0f, cell * 0.06f, 0f), new Vector3(cell * 0.9f, cell * 0.06f, cell * 0.9f), color);
            view.billboard = true;
            view.turret = new GameObject("Turret").transform;
            view.turret.SetParent(root.transform, false);
            view.turret.localPosition = new Vector3(0f, cell * 1.1f, 0f);
            view.splash = Line(root.transform, "Splash", color, cell * 0.05f, true);
            return view;
        }

        view.turret = Body(root.transform, tower.Def, cell, -1f);
        view.CollectModelParts(root.transform.Find("Model"));
        // The fire, ice and crystal towers and the pylon light the tiles round them (2026-12-11,
        // BoardLights); the light dims with the glow when the tower has no power.
        if (view.model != null && BoardLights.OfTower(tower.Def.Id, out Color glowColour, out float reach))
            view.glowLight = BoardLights.Point(root.transform, glowColour, reach, TowerLightIntensity, cell * 0.9f);
        view.splash = Line(root.transform, "Splash", color, cell * 0.05f, true);
        return view;
    }

    // The tower's model, or null when there is none (then it is drawn from primitives).
    // Loaded once per tower id.
    private static GameObject ModelOf(TowerDef def)
    {
        if (!models.TryGetValue(def.Id, out GameObject prefab))
        {
            prefab = Resources.Load<GameObject>("Towers/Tower_" + def.Id);
            models[def.Id] = prefab;
        }
        return prefab;
    }

    private void CollectModelParts(Transform found)
    {
        model = found;
        if (model == null) return;
        foreach (Transform t in model.GetComponentsInChildren<Transform>(true))
        {
            if (t.name.StartsWith("L2_")) level2Pieces.Add(t.gameObject);
            else if (t.name.StartsWith("L3_")) level3Pieces.Add(t.gameObject);
            if (t.name == "LevelRing") levelRing = t.GetComponent<Renderer>();
            if (t.name.Contains("Glow") && t.GetComponent<Renderer>() != null) glows.Add(t.GetComponent<Renderer>());
        }
    }

    private static void ShowLevel(Transform model, int level)
    {
        foreach (Transform t in model.GetComponentsInChildren<Transform>(true))
        {
            if (t.name.StartsWith("L2_")) t.gameObject.SetActive(level >= 2);
            else if (t.name.StartsWith("L3_")) t.gameObject.SetActive(level >= 3);
        }
    }

    // What a tower or a pylon looks like, built under `root`. alpha < 0: solid; otherwise a
    // see-through ghost of it (the hand's tower over the tile it would go on, 2026-10-28).
    // Returns the turret, which turns to aim (a pylon's never does).
    private static Transform Body(Transform root, TowerDef def, float cell, float alpha)
    {
        GameObject prefab = ModelOf(def);
        if (prefab != null)
        {
            GameObject instance = Instantiate(prefab, root, false);
            instance.name = "Model";
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.identity;
            instance.transform.localScale = Vector3.one * (cell / ModelTile);
            ShowLevel(instance.transform, 1);
            if (alpha >= 0f) SeeThrough(instance, alpha);
            Transform modelTurret = instance.transform.Find("Turret");
            if (modelTurret != null) return modelTurret;
            // A model without a Turret (it should have one): turn an empty at its top instead.
            var pivot = new GameObject("Turret").transform;
            pivot.SetParent(root, false);
            pivot.localPosition = new Vector3(0f, cell * 0.6f, 0f);
            return pivot;
        }

        Color color = ColorOfTower(def);
        Color dark = new Color(0.05f, 0.07f, 0.11f);
        var turret = new GameObject("Turret").transform;
        turret.SetParent(root, false);
        if (def.PowerCapacity > 0)
        {
            // A pylon is no tower (the student, 2026-10-28): a low square base, a thin mast with a
            // cross-arm, and a glowing orb on top, the colour of power.
            Color glow = new Color(1f, 0.86f, 0.3f);
            Part(PrimitiveType.Cube, root, new Vector3(0f, cell * 0.08f, 0f), new Vector3(cell * 0.56f, cell * 0.16f, cell * 0.56f), dark, alpha);
            Part(PrimitiveType.Cylinder, root, new Vector3(0f, cell * 0.55f, 0f), new Vector3(cell * 0.14f, cell * 0.45f, cell * 0.14f), color, alpha);
            Part(PrimitiveType.Cube, root, new Vector3(0f, cell * 0.72f, 0f), new Vector3(cell * 0.5f, cell * 0.05f, cell * 0.08f), color, alpha);
            Part(PrimitiveType.Sphere, root, new Vector3(0f, cell * 1.08f, 0f), new Vector3(cell * 0.3f, cell * 0.3f, cell * 0.3f), glow, alpha);
            turret.localPosition = new Vector3(0f, cell * 1.08f, 0f);
            return turret;
        }
        // From above: a ring in the colour of the damage type round a dark middle, so
        // that a tower reads as a tower and not as a wall tile.
        Part(PrimitiveType.Cylinder, root, new Vector3(0f, cell * 0.2f, 0f), new Vector3(cell * 0.92f, cell * 0.2f, cell * 0.92f), color, alpha);
        Part(PrimitiveType.Cylinder, root, new Vector3(0f, cell * 0.45f, 0f), new Vector3(cell * 0.62f, cell * 0.08f, cell * 0.62f), dark, alpha);
        turret.localPosition = new Vector3(0f, cell * 0.6f, 0f);
        Part(PrimitiveType.Cube, turret, new Vector3(0f, 0f, cell * 0.22f), new Vector3(cell * 0.2f, cell * 0.16f, cell * 0.6f), color, alpha);
        return turret;
    }

    // A see-through model of a tower or a pylon, for placing it.
    public static GameObject Ghost(TowerDef def, float cell, float alpha = 0.45f)
    {
        var root = new GameObject("Ghost " + def.Id);
        Body(root.transform, def, cell, alpha);
        return root;
    }

    // Turns a model into its ghost: every material becomes the see-through line material,
    // keeping its own colour at `alpha`. The ghost casts no shadow.
    private static void SeeThrough(GameObject instance, float alpha)
    {
        foreach (Renderer r in instance.GetComponentsInChildren<Renderer>(true))
        {
            Material[] own = r.sharedMaterials;
            var ghost = new Material[own.Length];
            for (int i = 0; i < own.Length; i++) ghost[i] = LineMaterial();
            r.sharedMaterials = ghost;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            for (int i = 0; i < own.Length; i++)
            {
                Color c = own[i] != null && own[i].HasProperty("_BaseColor") ? own[i].GetColor("_BaseColor") : Color.white;
                if (r.name == "LevelRing") c = ColorOfLevel(1);
                c.a = alpha;
                var block = new MaterialPropertyBlock();
                block.SetColor("_Color", c);
                r.SetPropertyBlock(block, i);
            }
        }
    }

    // Shows the tower's level (pips along its lower edge: none, one, two) and its
    // gear (a dot per piece along its upper edge). Called when either changes.
    public void Show(TowerState tower, int gearKinds)
    {
        if (marks != null) Destroy(marks.gameObject);
        marks = new GameObject("Marks").transform;
        marks.SetParent(transform, false);

        if (billboard)
        {
            // The figure carries the level in its frame; gear is a row of dots at its feet.
            GameObject figure = Figure(tower.Def, tower.Rarity, cell);
            figure.transform.SetParent(marks, false);
            int dots = 0;
            for (int slot = 0; slot < TowerState.MaxGearSlots; slot++)
            {
                if (tower.Gear[slot] == TowerState.NoGear) continue;
                Part(PrimitiveType.Sphere, marks, new Vector3((dots - 0.5f) * cell * 0.34f, cell * 0.2f, -cell * 0.42f), new Vector3(cell * 0.24f, cell * 0.24f, cell * 0.24f), ColorOfGear(tower.Gear[slot]));
                dots++;
            }
            return;
        }

        if (model != null)
        {
            // The model shows its level itself: its ring takes the level's colour, and the
            // level's pieces appear (a banner and trim from level 2, a crown and more glow at 3).
            foreach (GameObject piece in level2Pieces) piece.SetActive(tower.Rarity >= 2);
            foreach (GameObject piece in level3Pieces) piece.SetActive(tower.Rarity >= 3);
            if (levelRing != null)
            {
                var ring = new MaterialPropertyBlock();
                ring.SetColor("_BaseColor", ColorOfLevel(tower.Rarity));
                levelRing.SetPropertyBlock(ring);
            }
            // Gear: a dot per piece on the plinth's near edge, where the model does not hide it.
            int dot = 0;
            for (int slot = 0; slot < TowerState.MaxGearSlots; slot++)
            {
                if (tower.Gear[slot] == TowerState.NoGear) continue;
                Part(PrimitiveType.Sphere, marks, new Vector3((dot - 0.5f) * cell * 0.26f, cell * 0.17f, -cell * 0.40f), new Vector3(cell * 0.16f, cell * 0.16f, cell * 0.16f), ColorOfGear(tower.Gear[slot]));
                dot++;
            }
            return;
        }

        float y = cell * 0.7f;
        Color level = ColorOfLevel(tower.Rarity);
        // A rare or epic tower stands on a plate in its level's colour: the one mark
        // that is easy to see from above at any size.
        if (tower.Rarity > 1) Part(PrimitiveType.Cube, marks, new Vector3(0f, cell * 0.06f, 0f), new Vector3(cell * 0.98f, cell * 0.1f, cell * 0.98f), level);
        for (int i = 0; i < tower.Rarity - 1; i++)
        {
            float x = (i - (tower.Rarity - 2) * 0.5f) * cell * 0.26f;
            Part(PrimitiveType.Cube, marks, new Vector3(x, y, -cell * 0.36f), new Vector3(cell * 0.2f, cell * 0.06f, cell * 0.14f), level);
        }

        int shown = 0;
        for (int slot = 0; slot < TowerState.MaxGearSlots; slot++)
        {
            if (tower.Gear[slot] == TowerState.NoGear) continue;
            float x = (shown - 0.5f) * cell * 0.3f;
            Part(PrimitiveType.Sphere, marks, new Vector3(x, y, cell * 0.36f), new Vector3(cell * 0.2f, cell * 0.2f, cell * 0.2f), ColorOfGear(tower.Gear[slot]));
            shown++;
        }
    }

    // The tower has just hit `target` (world position). Called once per bolt: a shot
    // of several bolts arrives as several calls in one frame, each its own line.
    public void Fire(Vector3 target, float splashRadius)
    {
        if (Time.frameCount != shotFrame)
        {
            shotFrame = Time.frameCount;
            boltsThisFrame = 0;
            for (int i = 0; i < shots.Count; i++) shots[i].enabled = false;
        }
        if (boltsThisFrame >= MaxBolts) return;
        while (shots.Count <= boltsThisFrame) shots.Add(Line(transform, "Shot", color, cell * 0.07f, false));

        Vector3 from = turret.position;
        Vector3 flat = new Vector3(target.x - from.x, 0f, target.z - from.z);
        if (boltsThisFrame == 0 && flat.sqrMagnitude > 1e-6f) turret.rotation = Quaternion.LookRotation(flat);

        LineRenderer shot = shots[boltsThisFrame++];
        shot.positionCount = 2;
        shot.SetPosition(0, from);
        shot.SetPosition(1, target);
        shot.enabled = true;

        if (splashRadius > 0f)
        {
            DrawCircle(splash, target, splashRadius);
            splash.enabled = true;
        }
        shotUntil = Time.time + ShotSeconds;
    }

    void Update()
    {
        if (siegeShot != null && siegeShot.enabled && Time.time >= siegeUntil) siegeShot.enabled = false;
        if (Time.time < shotUntil) return;
        for (int i = 0; i < shots.Count; i++) shots[i].enabled = false;
        if (splash != null) splash.enabled = false;
    }

    public static void DrawCircle(LineRenderer line, Vector3 centre, float radius, int segments = 40)
    {
        line.loop = true;
        line.positionCount = segments;
        for (int i = 0; i < segments; i++)
        {
            float a = i * Mathf.PI * 2f / segments;
            line.SetPosition(i, centre + new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius));
        }
    }

    // A red ring at the tower's foot while it has no power (SimConfig.PowerRule).
    private LineRenderer noPower;

    // Knocked out by a siege (TowerState.KnockedOut): a grey ring and cross until the next build phase.
    private LineRenderer knockedRing, knockedCross;

    public void SetKnockedOut(bool knocked)
    {
        if (!knocked && knockedRing == null) return;
        if (knockedRing == null)
        {
            Color grey = new Color(0.55f, 0.55f, 0.58f, 0.95f);
            knockedRing = Line(transform, "KnockedOut", grey, cell * 0.1f, true);
            DrawCircle(knockedRing, transform.position + new Vector3(0f, cell * 0.14f, 0f), cell * 0.42f, 24);
            knockedCross = Line(transform, "KnockedOutCross", grey, cell * 0.1f, false);
            float r = cell * 0.3f, y = cell * 0.9f;
            knockedCross.positionCount = 5;
            knockedCross.SetPosition(0, transform.position + new Vector3(-r, y, -r));
            knockedCross.SetPosition(1, transform.position + new Vector3(r, y, r));
            knockedCross.SetPosition(2, transform.position + new Vector3(0f, y, 0f));
            knockedCross.SetPosition(3, transform.position + new Vector3(-r, y, r));
            knockedCross.SetPosition(4, transform.position + new Vector3(r, y, -r));
        }
        knockedRing.enabled = knocked;
        knockedCross.enabled = knocked;
    }

    // A siege shot landing on this tower: a thick line from the siege enemy, shown briefly.
    private LineRenderer siegeShot;
    private float siegeUntil;

    public void Bombarded(Vector3 from)
    {
        if (siegeShot == null) siegeShot = Line(transform, "SiegeShot", new Color(0.95f, 0.6f, 0.1f, 0.95f), cell * 0.18f, false);
        siegeShot.positionCount = 2;
        siegeShot.SetPosition(0, from);
        siegeShot.SetPosition(1, transform.position + new Vector3(0f, cell * 0.5f, 0f));
        siegeShot.enabled = true;
        siegeUntil = Time.time + 0.35f;
    }

    public void SetPowered(bool powered)
    {
        SetGlow(powered);
        if (powered && powerRing == null && model != null)
        {
            powerRing = Line(transform, "Powered", new Color(0.55f, 1f, 0.25f, 0.85f), cell * 0.045f, true);
            powerRing.useWorldSpace = false;   // local, so it goes with the tower when it is moved
            const int points = 32;
            powerRing.positionCount = points;
            for (int i = 0; i < points; i++)
            {
                float a = i * Mathf.PI * 2f / points;
                powerRing.SetPosition(i, new Vector3(Mathf.Cos(a) * cell * 0.5f, cell * 0.04f, Mathf.Sin(a) * cell * 0.5f));
            }
        }
        if (powerRing != null && powerRing.enabled != powered) powerRing.enabled = powered;
        if (powered && noPower == null) return;
        if (noPower == null)
        {
            noPower = Line(transform, "NoPower", new Color(1f, 0.25f, 0.2f, 0.95f), cell * 0.08f, true);
            const int points = 24;
            noPower.positionCount = points;
            for (int i = 0; i < points; i++)
            {
                float a = i * Mathf.PI * 2f / points;
                noPower.SetPosition(i, transform.position + new Vector3(Mathf.Cos(a) * cell * 0.48f, cell * 0.12f, Mathf.Sin(a) * cell * 0.48f));
            }
        }
        noPower.enabled = !powered;
    }

    // A model's glowing pieces (the pylon's runes, the shard's crystal, the brazier's fire) go
    // dim while the tower has no power. Only when the state changes: this is called every frame.
    private void SetGlow(bool lit)
    {
        int state = lit ? 1 : 0;
        if (state == glowState) return;
        glowState = state;
        if (glowLight != null) glowLight.intensity = lit ? TowerLightIntensity : TowerLightIntensity * 0.1f;
        foreach (Renderer r in glows)
        {
            Material[] mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] == null || !mats[i].HasProperty("_EmissionColor")) continue;
                var block = new MaterialPropertyBlock();
                if (!lit) block.SetColor("_EmissionColor", mats[i].GetColor("_EmissionColor") * 0.15f);
                r.SetPropertyBlock(block, i);   // an empty block puts the material's own glow back
            }
        }
    }

    public static LineRenderer Line(Transform parent, string name, Color color, float width, bool loop)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var line = go.AddComponent<LineRenderer>();
        line.sharedMaterial = LineMaterial();
        line.useWorldSpace = true;
        line.startWidth = line.endWidth = width;
        line.startColor = line.endColor = color;
        line.loop = loop;
        line.numCapVertices = 2;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        line.receiveShadows = false;
        line.positionCount = 0;
        line.enabled = false;
        return line;
    }

    // The material of every shape the views make at run time. A primitive's own default
    // material is the built-in one, which a built URP player draws pink (seen in the
    // first build sent to a tester, 2026-10-14); in the editor Unity swaps it silently.
    // This one is an asset in a Resources folder, so it and its shader are in every build.
    public static Material SolidMaterial()
    {
        if (solidMaterial == null) solidMaterial = Resources.Load<Material>("ViewLit");
        return solidMaterial;
    }

    private static Material solidMaterial;

    public static void UseSolidMaterial(GameObject primitive)
    {
        Material solid = SolidMaterial();
        if (solid != null) primitive.GetComponent<MeshRenderer>().sharedMaterial = solid;
    }

    private static void Part(PrimitiveType type, Transform parent, Vector3 localPosition, Vector3 scale, Color color, float alpha = -1f)
    {
        GameObject part = GameObject.CreatePrimitive(type);
        Destroy(part.GetComponent<Collider>());
        part.transform.SetParent(parent, false);
        part.transform.localPosition = localPosition;
        part.transform.localScale = scale;

        var block = new MaterialPropertyBlock();
        if (alpha >= 0f)
        {
            // A ghost: the see-through line material, which takes _Color with its alpha.
            part.GetComponent<MeshRenderer>().sharedMaterial = LineMaterial();
            color.a = alpha;
            block.SetColor("_Color", color);
        }
        else
        {
            UseSolidMaterial(part);
            block.SetColor("_BaseColor", color);
        }
        part.GetComponent<MeshRenderer>().SetPropertyBlock(block);
    }
}
