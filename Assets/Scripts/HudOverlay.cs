using System.Collections.Generic;
using Thesis.Sim;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The HUD of the approved mockup (2026-10-27): bars and icons where the screen had lines of
// text. Top left the core's health and the wave's progress; top centre the director's line;
// top right ore, power and research as badges over the base panel; under it the enemies of
// the wave as coloured chips, then the damage panel; bottom right pause, speed and the wave
// button (start, or restart while a wave runs). It hides the old texts and buttons it
// replaces, and calls the same methods they did. A view only, like the rest of the HUD.
//
// DeckBar adds it to the Canvas, so no scene holds it.
public class HudOverlay : MonoBehaviour
{
    public static readonly Color Panel = new Color(0.067f, 0.102f, 0.169f, 0.96f);
    public static readonly Color Edge = new Color(0.14f, 0.2f, 0.29f, 1f);
    public static readonly Color Ink = new Color(0.043f, 0.071f, 0.125f, 1f);
    public static readonly Color Track = new Color(0.118f, 0.161f, 0.231f, 1f);
    public static readonly Color Gold = new Color(0.96f, 0.72f, 0.18f, 1f);
    public static readonly Color Teal = new Color(0.18f, 0.83f, 0.75f, 1f);
    public static readonly Color Bright = new Color(0.9f, 0.91f, 0.92f, 1f);
    public static readonly Color Dim = new Color(0.58f, 0.64f, 0.72f, 1f);
    private static readonly Color Red = new Color(0.97f, 0.44f, 0.44f, 1f);
    private static readonly Color Amber = new Color(0.98f, 0.75f, 0.14f, 1f);

    private SimHost host;
    private PlayerBuilder builder;
    private CanvasDashboard dashboard;
    private TowerShopPanel shop;
    private DamagePanel damage;
    private GameSpeedController speed;
    private WaveSpawner waves;
    private RectTransform canvasRect;

    private Image hpFill, waveFill;
    private TextMeshProUGUI hpText, waveTitle, waveNote;
    private RectTransform banner;
    private TextMeshProUGUI bannerText;
    // The top banner (the director's line, or "build, then start"). Off since 2026-11-24.
    public static bool showWaveLine = false;
    private TextMeshProUGUI oreText, incomeText, powerText, researchText;
    private RectTransform powerBadge;
    private RectTransform chipsCard;
    private TextMeshProUGUI chipsTitle;
    private readonly List<(GameObject root, Image swatch, TextMeshProUGUI label)> chips = new List<(GameObject, Image, TextMeshProUGUI)>();
    private readonly List<(Image outline, TextMeshProUGUI label)> speedButtons = new List<(Image, TextMeshProUGUI)>();
    private Image pauseOutline, pauseIcon, mainOutline, mainIcon, againOutline;
    private TextMeshProUGUI mainLabel, againLabel;
    private GameObject againRoot;

    void Start()
    {
        host = SimHost.Find();
        builder = FindFirstObjectByType<PlayerBuilder>();
        dashboard = GetComponent<CanvasDashboard>() ?? FindFirstObjectByType<CanvasDashboard>();
        shop = FindFirstObjectByType<TowerShopPanel>();
        damage = GetComponent<DamagePanel>();
        speed = FindFirstObjectByType<GameSpeedController>();
        waves = FindFirstObjectByType<WaveSpawner>();
        canvasRect = GetComponent<RectTransform>();
        if (shop != null) shop.hudHeader = true;
        Build();
    }

    // The layout of the war table (2026-12-11, Docs/superpowers/specs/2026-12-11-daylight-ground-ui-design.md
    // §5): the keep plaque top left, the resource plank top right with the next wave's scroll
    // under it, Start wave as the one gold button bottom right with the speeds above it. The
    // frames come from UiKit; without the kit's sprites they fall back to the old rounded panels.
    private const float HpBar = 262f, WaveBar = 176f;
    private Image legendButton;

    private void Build()
    {
        // Top left: the keep plaque, the core and the wave.
        RectTransform status = Rect("Status", transform, new Vector2(0f, 1f), new Vector2(14f, -12f), new Vector2(450f, 96f));
        UiKit.Frame(status, "Plaque", Panel).raycastTarget = false;
        Place(UiKit.Icon(status, "Heart", 30f), new Vector2(22f, -14f));
        Bar(status, new Vector2(62f, -18f), new Vector2(HpBar, 22f), "BarFill_Core", Red, out hpFill);
        hpText = Label(status, "", 22, UiKit.Ink, TextAlignmentOptions.Left, new Vector2(340f, -14f), new Vector2(96f, 30f), true);
        waveTitle = Label(status, "", 22, UiKit.Ink, TextAlignmentOptions.Left, new Vector2(24f, -54f), new Vector2(130f, 30f), true);
        Bar(status, new Vector2(148f, -60f), new Vector2(WaveBar, 18f), "BarFill_Wave", Gold, out waveFill);
        waveNote = Label(status, "", 16, InkSoft, TextAlignmentOptions.Left, new Vector2(340f, -56f), new Vector2(100f, 26f), false);

        // Top centre: the director's line (off since 2026-11-24; kept for the overlay switch).
        banner = Rect("Banner", transform, new Vector2(0.5f, 1f), new Vector2(-330f, -18f), new Vector2(660f, 46f));
        UiKit.Frame(banner, "Tooltip", Panel).raycastTarget = false;
        bannerText = Label(banner, "", 19, UiKit.Ink, TextAlignmentOptions.Left, new Vector2(24f, -9f), new Vector2(596f, 28f), false);
        bannerText.textWrappingMode = TextWrappingModes.Normal; // a long line wraps (FitBanner)

        // Top right: the resource plank, ore, power, research; the legend button beside it.
        RectTransform plank = Rect("Plank", transform, new Vector2(1f, 1f), new Vector2(-14f, -12f), new Vector2(PlankWidth, 62f));
        plank.pivot = new Vector2(1f, 1f);
        plank.anchoredPosition = new Vector2(-14f, -12f);
        UiKit.Frame(plank, "Badge", Ink).raycastTarget = false;
        Place(UiKit.Icon(plank, "Ore", 34f), new Vector2(20f, -14f));
        oreText = Label(plank, "", 28, UiKit.GoldText, TextAlignmentOptions.Left, new Vector2(58f, -14f), new Vector2(70f, 34f), true);
        incomeText = Label(plank, "", 16, new Color(0.6f, 0.95f, 0.55f, 1f), TextAlignmentOptions.Left, new Vector2(124f, -21f), new Vector2(52f, 22f), true);
        powerBadge = Rect("Power", plank, new Vector2(0f, 1f), new Vector2(180f, 0f), new Vector2(120f, 62f));
        Place(UiKit.Icon(powerBadge, "Power", 30f), new Vector2(4f, -16f));
        powerText = Label(powerBadge, "", 24, UiKit.Cream, TextAlignmentOptions.Left, new Vector2(38f, -15f), new Vector2(80f, 32f), true);
        researchIcon = UiKit.Icon(plank, "Research1", 32f);
        Place(researchIcon, new Vector2(300f, -15f));
        researchText = Label(plank, "", 20, UiKit.Cream, TextAlignmentOptions.Left, new Vector2(338f, -17f), new Vector2(60f, 28f), true);
        Button legend = UiKit.Button(transform, "Stone", "", () => { if (shop != null) shop.legendOpen = !shop.legendOpen; });
        RectTransform lr = (RectTransform)legend.transform;
        lr.anchorMin = lr.anchorMax = lr.pivot = new Vector2(1f, 1f);
        lr.anchoredPosition = new Vector2(-14f - PlankWidth - 8f, -18f);
        lr.sizeDelta = new Vector2(50f, 50f);
        Place(UiKit.Icon(legend.transform, "Legend", 30f), new Vector2(10f, -10f));
        legendButton = (Image)legend.targetGraphic;
        // Left of it: the pause menu's button, three bars (PauseMenu; Esc opens it too).
        Button menu = UiKit.Button(transform, "Stone", "", PauseMenu.Open);
        RectTransform mr = (RectTransform)menu.transform;
        mr.anchorMin = mr.anchorMax = mr.pivot = new Vector2(1f, 1f);
        mr.anchoredPosition = new Vector2(-14f - PlankWidth - 8f - 50f - 8f, -18f);
        mr.sizeDelta = new Vector2(50f, 50f);
        for (int i = 0; i < 3; i++)
        {
            RectTransform bar = Rect("Bar", menu.transform, new Vector2(0f, 1f), new Vector2(13f, -15f - i * 8f), new Vector2(24f, 4f));
            Image line = bar.gameObject.AddComponent<Image>();
            line.color = new Color(0.3f, 0.24f, 0.18f);   // the ink of the pause icon
            line.raycastTarget = false;
        }

        // Under the plank: the enemies of the wave, on a parchment scroll.
        chipsCard = Rect("WaveChips", transform, new Vector2(1f, 1f), new Vector2(-14f - PlankWidth, -ChipsTop), new Vector2(PlankWidth, 92f));
        UiKit.Frame(chipsCard, "Tooltip", Panel).raycastTarget = false;
        chipsTitle = Label(chipsCard, "", 15, InkSoft, TextAlignmentOptions.Left, new Vector2(18f, -10f), new Vector2(380f, 22f), true);
        for (int i = 0; i < 5; i++)
        {
            RectTransform chip = Rect("Chip", chipsCard, new Vector2(0f, 1f), new Vector2(16f + i * 78f, -36f), new Vector2(74f, 42f));
            Image back = chip.gameObject.AddComponent<Image>();
            UiKit.Dress(back, "Slot", Ink);
            back.raycastTarget = false;
            Image swatch = Square(chip, new Vector2(9f, -14f), 14f);
            TextMeshProUGUI label = Label(chip, "", 15, UiKit.Cream, TextAlignmentOptions.Left, new Vector2(28f, -4f), new Vector2(46f, 34f), true);
            label.lineSpacing = -30f;
            chips.Add((chip.gameObject, swatch, label));
        }

        // Bottom right: the speeds and pause above, Start wave below, the wave again on top.
        RectTransform controls = Rect("Controls", transform, new Vector2(1f, 0f), new Vector2(-14f - ControlsWidth, 14f + 64f + 8f + 52f + 8f + 50f), new Vector2(ControlsWidth, 180f));
        RectTransform again = KitButton(controls, "Stone", new Vector2(0f, 0f), new Vector2(ControlsWidth, 50f), () => { if (host != null) host.RetryWave(); }, out againOutline);
        againLabel = again.GetComponentInChildren<TextMeshProUGUI>();
        againLabel.fontSize = 17f;
        againRoot = again.gameObject;
        RectTransform pause = KitButton(controls, "Stone", new Vector2(0f, -58f), new Vector2(64f, 52f), () => { if (speed != null) speed.TogglePause(); }, out pauseOutline);
        pauseIcon = UiKit.Icon(pause, "Pause", 30f);
        pauseIcon.color = new Color(0.3f, 0.24f, 0.18f, 1f);   // the pale icon darkened to ink, to read on stone
        Place(pauseIcon, new Vector2(17f, -11f));
        pauseRoot = pause.gameObject;
        for (int i = 0; i < 3; i++)
        {
            int index = i;
            RectTransform b = KitButton(controls, "Stone", new Vector2(72f + i * 78f, -58f), new Vector2(72f, 52f), () => { if (speed != null) speed.SetSpeedIndex(index); }, out Image outline);
            string tag = speed != null && i < speed.speedLevels.Length ? Mathf.RoundToInt(speed.speedLevels[i]) + "×" : (i + 1) + "×";
            TextMeshProUGUI l = b.GetComponentInChildren<TextMeshProUGUI>();
            l.text = tag;   // the pale chevron icons were lost on the stone: the number says it
            l.fontSize = 22f;
            speedButtons.Add((outline, l));
        }
        RectTransform main = KitButton(controls, "Gold", new Vector2(0f, -118f), new Vector2(ControlsWidth, 64f), MainPressed, out mainOutline);
        mainLabel = main.GetComponentInChildren<TextMeshProUGUI>();
        mainLabel.fontSize = 22f;
        mainIcon = null;
    }

    private const float PlankWidth = 430f, ControlsWidth = 306f, ChipsTop = 82f;   // as wide as the damage panel, one column
    private static readonly Color InkSoft = new Color(0.38f, 0.3f, 0.22f, 1f);
    private Image researchIcon;
    private GameObject pauseRoot;

    // A kit button placed top-left at `at` in `parent`, its Image returned as `outline`.
    private static RectTransform KitButton(Transform parent, string kind, Vector2 at, Vector2 size, System.Action onClick, out Image outline)
    {
        Button button = UiKit.Button(parent, kind, "", onClick);
        var r = (RectTransform)button.transform;
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(0f, 1f);
        r.anchoredPosition = at;
        r.sizeDelta = size;
        outline = (Image)button.targetGraphic;
        return r;
    }

    private static void Place(Image image, Vector2 at)
    {
        RectTransform r = image.rectTransform;
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(0f, 1f);
        r.anchoredPosition = at;
    }

    private void MainPressed()
    {
        if (builder == null || host == null) return;
        if (builder.IsBuildPhase) { if (waves != null) waves.StartWave(); }
        else host.RetryWave();
    }

    void LateUpdate()
    {
        if (host == null || host.State == null || builder == null) return;
        SimState s = host.State;
        SimConfig c = host.Config;
        HideReplaced();

        // The core and the wave.
        float hp = Mathf.Clamp01(s.CoreHp / (float)Mathf.Max(1, c.CoreMaxHp));
        SetFill(hpFill, hp);
        Set(hpText, Mathf.Max(0, s.CoreHp) + "/" + c.CoreMaxHp);
        bool build = builder.IsBuildPhase;
        if (build)
        {
            Set(waveTitle, "WAVE " + (s.WaveIndex + 1));
            SetFill(waveFill, 0f);
            Set(waveNote, "build");
        }
        else
        {
            int total = s.CurrentPlan != null ? s.CurrentPlan.TotalAgents() : 0;
            int done = s.CurrentOutcome != null ? s.CurrentOutcome.Killed + s.CurrentOutcome.Leaked + s.CurrentOutcome.Removed : 0;
            Set(waveTitle, "WAVE " + s.WaveIndex);
            SetFill(waveFill, total > 0 ? Mathf.Clamp01(done / (float)total) : 0f);
            Set(waveNote, Mathf.Max(0, total - done) + " left");
        }

        // The director's line; in a build phase without one, what to do.
        WavePlan plan = build ? s.NextPlan : s.CurrentPlan;
        string line = plan != null ? (Thesis.Director.AnnouncementTable.Line(plan.AnnouncementId) ?? RoughDirector.Line(plan.AnnouncementId)) : null;
        if (line == null && build && !builder.ChoosingCore) line = "Build, then start the wave.";
        // The student, 2026-11-24: "we don't need to tell the player anything". No banner: the waves
        // speak for themselves. The director still writes its line into telemetry (the
        // announcement); gate G7 then rests on players noticing unprompted (CLAUDE.md §6).
        if (!showWaveLine) line = null;
        banner.gameObject.SetActive(line != null && !builder.ChoosingCore);
        if (line != null && line != bannerText.text) { Set(bannerText, line); FitBanner(); }

        // Ore, power, research.
        Set(oreText, s.BuildBudget.ToString("0"));
        Set(incomeText, "+" + (builder.BuildMenu ? builder.ExpectedIncome : c.StipendPerWave));
        powerBadge.gameObject.SetActive(builder.PowerRule);
        if (builder.PowerRule)
        {
            builder.PowerCount(out int powered, out int standing);
            Set(powerText, powered + "<size=70%><color=#d8c9a8>/" + standing + "</color></size>");
        }
        Set(researchText, Roman(s.ResearchLevel));
        Sprite tier = UiKit.Sprite("Icon_Research" + Mathf.Clamp(s.ResearchLevel, 1, 3));
        if (tier != null && researchIcon.sprite != tier) researchIcon.sprite = tier;

        // The wave's enemies, by type, on the scroll under the plank; the route key and the
        // damage panel fold in under it.
        float chipsTop = ChipsTop;
        Set(chipsTitle, build ? "NEXT WAVE" : "IN THIS WAVE");
        var names = new List<string>();
        var counts = new List<int>();
        if (plan != null && plan.Groups != null)
            foreach (AgentGroup g in plan.Groups)
            {
                int at = names.IndexOf(g.Archetype);
                if (at < 0) { names.Add(g.Archetype); counts.Add(g.Count); } else counts[at] += g.Count;
            }
        chipsCard.gameObject.SetActive(names.Count > 0);
        for (int i = 0; i < chips.Count; i++)
        {
            bool shown = i < names.Count;
            if (chips[i].root.activeSelf != shown) chips[i].root.SetActive(shown);
            if (!shown) continue;
            chips[i].swatch.color = EnemyColor(names[i]);
            Set(chips[i].label, counts[i] + "\n<size=11><color=#94a3b8>" + names[i] + "</color></size>");
        }
        float below = chipsTop + (names.Count > 0 ? 100f : 0f);
        if (shop != null) below += shop.PlaceLegend(below, PlankWidth, 14f);
        // On a short canvas (21:9 is 810 units tall) the column could reach the controls: the damage
        // panel is told the room left above them and shows only the rows that fit (review 2026-12-11).
        if (damage != null) { damage.top = -below; damage.room = RoomAboveControls(below); }
        legendButton.sprite = UiKit.Sprite(shop != null && shop.legendOpen ? "Button_Stone_Pressed" : "Button_Stone_Normal") ?? legendButton.sprite;

        // Pause, speed and the wave buttons. Pause only works while a wave runs, so it is
        // hidden in a build phase rather than greyed (the spec: what the phase cannot use goes).
        bool paused = speed != null && speed.IsPaused;
        if (pauseRoot.activeSelf != !build) pauseRoot.SetActive(!build);
        Sprite pauseSprite = UiKit.Sprite(paused ? "Icon_Speed1" : "Icon_Pause");
        pauseIcon.sprite = pauseSprite != null ? pauseSprite : HudArt.Icon(paused ? "play" : "pause");
        Pressed(pauseOutline, "Stone", paused);
        for (int i = 0; i < speedButtons.Count; i++)
            Pressed(speedButtons[i].outline, "Stone", speed != null && !paused && speed.SpeedIndex == i);
        bool canRestart = host.CanRetryWave;
        // The one gold button starts the wave; while a wave runs it restarts it, in stone.
        UiKit.Dress(mainOutline, "Button_" + (build ? "Gold" : "Stone") + "_Normal", build ? Gold : Amber);
        var mainButton = mainOutline.GetComponent<Button>();
        mainButton.spriteState = KitStates(build ? "Gold" : "Stone", mainButton.spriteState);
        mainButton.interactable = build || canRestart;
        Set(mainLabel, build ? "START WAVE " + (s.WaveIndex + 1) : canRestart ? "RESTART WAVE " + host.RetryWaveNumber : "WAVE " + s.WaveIndex);
        bool again = build && canRestart && s.WaveIndex > 0;
        if (againRoot.activeSelf != again) againRoot.SetActive(again);
        if (again) Set(againLabel, "PLAY WAVE " + host.RetryWaveNumber + " AGAIN");
    }

    // A stone button shown sunk while its setting is on (the speed in use, pause while paused).
    private static void Pressed(Image image, string kind, bool on)
    {
        Sprite s = UiKit.Sprite("Button_" + kind + (on ? "_Pressed" : "_Normal"));
        if (s != null) { if (image.sprite != s) image.sprite = s; }
        else image.color = on ? Teal : Edge;
    }

    private static SpriteState KitStates(string kind, SpriteState fallback)
    {
        if (UiKit.Sprite("Button_" + kind + "_Hover") == null) return fallback;
        return new SpriteState
        {
            highlightedSprite = UiKit.Sprite("Button_" + kind + "_Hover"),
            selectedSprite = UiKit.Sprite("Button_" + kind + "_Normal"),
            pressedSprite = UiKit.Sprite("Button_" + kind + "_Pressed"),
            disabledSprite = UiKit.Sprite("Button_" + kind + "_Disabled"),
        };
    }

    private float RoomAboveControls(float below)
    {
        float h = canvasRect != null ? canvasRect.rect.height : 1080f;
        float controlsTop = againRoot != null && againRoot.activeSelf ? 196f : 146f;   // with "play again", without it
        return h - controlsTop - 8f - below;
    }

    private static string Roman(int tier) { return tier >= 3 ? "III" : tier == 2 ? "II" : "I"; }

    // What this HUD replaces: the old texts and the old Start, speed and pause buttons.
    private void HideReplaced()
    {
        if (dashboard == null) return;
        if (dashboard.healthText != null && dashboard.healthText.gameObject.activeSelf) dashboard.healthText.gameObject.SetActive(false);
        if (dashboard.waveText != null && dashboard.waveText.gameObject.activeSelf) dashboard.waveText.gameObject.SetActive(false);
        if (dashboard.startWaveButton != null)
        {
            GameObject group = dashboard.startWaveButton.transform.parent.gameObject;
            if (group.activeSelf) group.SetActive(false);
        }
    }

    public static Color EnemyColor(string archetype)
    {
        switch (archetype)
        {
            case "swarm": return new Color(1f, 0.9f, 0.4f);   // light yellow (2026-11-24, the student: it was the walkers' pink)
            case "sapper": return new Color(0.7f, 0.52f, 0.34f);  // earth brown (2026-11-24)
            case "flyer": return new Color(0.38f, 0.65f, 0.98f);
            case "brute": return new Color(0.86f, 0.15f, 0.15f);
            case "runner": return new Color(0.97f, 0.98f, 0.99f);
            case "armored": return new Color(0.58f, 0.64f, 0.72f);
            case "ember": return new Color(0.98f, 0.45f, 0.09f);
            case "frostborn": return new Color(0.4f, 0.91f, 0.98f);
            case "bats": return new Color(0.65f, 0.55f, 0.98f);
            case "raider": return new Color(0.29f, 0.87f, 0.5f);
            case "siege": return new Color(0.85f, 0.64f, 0.15f);
            default: return new Color(0.91f, 0.47f, 0.98f); // the plain walker, the colour of its route
        }
    }

    // --- building blocks ---

    private RectTransform Badge(string name, Vector2 at, Vector2 size, bool rightmost = false)
    {
        RectTransform r = Rect(name, transform, new Vector2(1f, 1f), at, size);
        r.pivot = new Vector2(1f, 1f);
        r.anchoredPosition = at;
        Card(r, Ink, Edge);
        return r;
    }

    private static void Card(RectTransform r, Color fill, Color edge)
    {
        Image outline = r.gameObject.AddComponent<Image>();
        outline.sprite = HudArt.Rounded(10);
        outline.type = Image.Type.Sliced;
        outline.color = edge;
        outline.raycastTarget = false;
        RectTransform inner = Rect("Fill", r, new Vector2(0f, 0f), Vector2.zero, Vector2.zero);
        inner.anchorMin = Vector2.zero;
        inner.anchorMax = Vector2.one;
        inner.offsetMin = new Vector2(1.5f, 1.5f);
        inner.offsetMax = new Vector2(-1.5f, -1.5f);
        Image back = inner.gameObject.AddComponent<Image>();
        back.sprite = HudArt.Rounded(9);
        back.type = Image.Type.Sliced;
        back.color = fill;
        back.raycastTarget = false;
    }

    private static RectTransform Button(Transform parent, Vector2 at, Vector2 size, System.Action onClick, out Image outline)
    {
        RectTransform r = Rect("Button", parent, new Vector2(0f, 1f), at, size);
        Card(r, Ink, Edge);
        outline = r.GetComponent<Image>();
        outline.raycastTarget = true;
        Button button = r.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        button.onClick.AddListener(() => onClick());
        return r;
    }

    // A bar in a wooden frame: the fill is a child stretched from the left, its width a share
    // of the inner width (SetFill).
    private static void Bar(Transform parent, Vector2 at, Vector2 size, string fillSprite, Color color, out Image fill)
    {
        RectTransform track = Rect("Track", parent, new Vector2(0f, 1f), at, size);
        Image t = track.gameObject.AddComponent<Image>();
        UiKit.Dress(t, "BarFrame", Track);
        t.raycastTarget = false;
        RectTransform f = Rect("Fill", track, new Vector2(0f, 0.5f), Vector2.zero, size);
        f.anchorMin = new Vector2(0f, 0f);
        f.anchorMax = new Vector2(0f, 1f);
        f.pivot = new Vector2(0f, 0.5f);
        f.offsetMin = new Vector2(4f, 4f);
        f.offsetMax = new Vector2(4f, -4f);
        fill = f.gameObject.AddComponent<Image>();
        UiKit.Dress(fill, fillSprite, color);
        fill.raycastTarget = false;
    }

    private static void SetFill(Image fill, float share)
    {
        RectTransform f = fill.rectTransform;
        float inner = ((RectTransform)f.parent).rect.width - 8f;
        float w = Mathf.Max(0f, inner * Mathf.Clamp01(share));
        if (!Mathf.Approximately(f.sizeDelta.x, w)) f.sizeDelta = new Vector2(w, f.sizeDelta.y);
        if (fill.enabled != (share > 0f)) fill.enabled = share > 0f;
    }

    private static Image Square(Transform parent, Vector2 at, float size)
    {
        RectTransform r = Rect("Swatch", parent, new Vector2(0f, 1f), at, new Vector2(size, size));
        Image image = r.gameObject.AddComponent<Image>();
        image.sprite = HudArt.Rounded(3);
        image.type = Image.Type.Sliced;
        image.raycastTarget = false;
        return image;
    }

    private static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 at, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var r = (RectTransform)go.transform;
        r.anchorMin = r.anchorMax = anchor;
        r.pivot = new Vector2(0f, 1f);
        r.anchoredPosition = at;
        r.sizeDelta = size;
        return r;
    }

    private static TextMeshProUGUI Label(Transform parent, string text, float size, Color color, TextAlignmentOptions align, Vector2 at, Vector2 box, bool bold)
    {
        RectTransform rect = Rect("Text", parent, new Vector2(0f, 1f), at, box);
        var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
        label.text = text;
        label.fontSize = size;
        label.color = color;
        label.alignment = align;
        label.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        UiKit.UseFont(label, bold && size >= 20f);   // the kit's fonts: Cinzel for headings and big numbers
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.overflowMode = TextOverflowModes.Overflow;
        label.raycastTarget = false;
        return label;
    }

    // The banner's card fits its line (2026-10-28, the student: the director's warnings ran
    // over the outline): as wide as the text up to BannerMaxText, wrapped and taller beyond it.
    private const float BannerMaxText = 760f;
    private void FitBanner()
    {
        float width = Mathf.Min(BannerMaxText, Mathf.Max(200f, bannerText.GetPreferredValues(bannerText.text).x));
        float height = bannerText.GetPreferredValues(bannerText.text, width, 0f).y;
        bannerText.rectTransform.sizeDelta = new Vector2(width, height);
        banner.sizeDelta = new Vector2(width + 66f, Mathf.Max(46f, height + 18f));
        banner.anchoredPosition = new Vector2(-banner.sizeDelta.x * 0.5f, -18f);
    }

    private static void Set(TextMeshProUGUI label, string text) { if (label.text != text) label.text = text; }
}
