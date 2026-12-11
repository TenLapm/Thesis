using System.Collections.Generic;
using Thesis.Sim;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// The bar along the bottom of the screen (2026-10-14, the "Arknights look" trial): what
// a turn allows (moves, wall tiles), the bench as a row of tower cards, and the gear
// inventory. A card or a piece of gear is used by DRAGGING it: onto a tile, onto a
// tower, onto a bench slot. Clicking still works (click the card, then the place).
// A card that explains a tower in full is shown beside the mouse's tower or bench card.
//
// It builds its own UI under the Canvas, shows state every frame and forwards what the
// mouse did to PlayerBuilder. Every rule is the simulation's.
public class DeckBar : MonoBehaviour
{
    public PlayerBuilder playerBuilder;
    public SimHost simHost;
    public CanvasDashboard dashboard;

    [Header("Layout, in the Canvas's reference pixels")]
    public float height = 200f;
    public float rightInset = 458f; // the shop panel and its margins

    private static readonly Color PanelColor = new Color(0.07f, 0.1f, 0.17f, 0.94f);
    private static readonly Color CardColor = new Color(0.06f, 0.09f, 0.15f, 1f);
    private static readonly Color CardSelected = new Color(0.06f, 0.2f, 0.18f, 1f);
    private static readonly Color Edge = new Color(0.14f, 0.19f, 0.29f, 1f);
    private static readonly Color Teal = new Color(0.18f, 0.83f, 0.75f, 1f);
    private static readonly Color Gold = new Color(0.98f, 0.75f, 0.14f, 1f);
    private static readonly Color Dim = new Color(0.58f, 0.64f, 0.72f, 1f);
    private static readonly Color Bright = new Color(0.9f, 0.91f, 0.92f, 1f);

    private class Slot
    {
        public DragCard card;
        public Image outline, fill, icon;
        public TextMeshProUGUI name, line1, line2, line3;
    }

    private class Action
    {
        public GameObject root;
        public Image outline;
        public TextMeshProUGUI label;
        public CanvasGroup group;
    }

    private RectTransform bar, benchArea, gearArea, info, dragIcon, spareArea;
    private TextMeshProUGUI spareText;
    private readonly List<Slot> spare = new List<Slot>();
    private readonly List<Action> spareSell = new List<Action>();
    private TextMeshProUGUI movesValue, wallsValue, wallsNote, benchTitle, infoText, coreText;
    private Action buyMove, buyWalls, confirmCore;
    private Image dragImage;
    private readonly List<Slot> bench = new List<Slot>();
    private readonly List<Slot> gear = new List<Slot>();
    private readonly List<RaycastResult> hits = new List<RaycastResult>();
    private RectTransform canvasRect;
    private int hoverBench = -1;

    // The build section (SimConfig.BuildMenu, 2026-10-23), after RimWorld's architect
    // menu: a column of categories, and beside it what the chosen one holds.
    private class Item
    {
        public GameObject root;
        public Image outline, fill, icon, gem;
        public TextMeshProUGUI name, price, note;
        public CanvasGroup group;
        public System.Action onClick;
        public Sprite plain, picture;   // the icon's own sprite; the portrait or kit icon, if any
        public string tip;     // the card's body (rich text); the note when null
        public TowerDef def;   // a tower or pylon: the card shows its stat bars
        public string noteText;
        public string title, cost;
        public Color color;
    }

    private RectTransform buildArea, tipBox;
    private TextMeshProUGUI tipText, movesLabel, wallsLabel;
    private Action undoButton, redoButton, retryButton;
    // The inspect pane's commands (2026-10-24): for a tower, upgrade, target, move, sell;
    // for a collector, sell.
    private readonly List<Action> gizmos = new List<Action>();
    private readonly List<Action> categoryButtons = new List<Action>();
    private readonly List<Image> categoryIcons = new List<Image>();
    private readonly List<Item> items = new List<Item>();
    private int category;
    // The tabs of the war table (2026-12-11, the spec §5): walls first, because a wall is what a
    // tower stands on; the upgrade and target tools sit with the gear under UPGRADES.
    private static readonly string[] Categories = { "WALLS", "TOWERS", "ECONOMY", "UPGRADES" };
    private static readonly string[] CategoryIcons = { "flag", "tower", "gem", "up" };
    private const float ItemWidth = 160f;
    private const float ItemHeight = 70f;
    private const int ItemsPerRow = 4;

    private const float BenchCardWidth = 178f;
    private const float GearSlotWidth = 134f;
    private const float GearSlotHeight = 72f;

    private SimHost Host => simHost != null ? simHost : (simHost = SimHost.Find());

    // True from the moment something is dragged off the HUD until it is dropped.
    public bool Dragging { get; private set; }

    void Awake()
    {
        if (playerBuilder == null) playerBuilder = FindFirstObjectByType<PlayerBuilder>();
        if (playerBuilder != null) playerBuilder.deckBar = this;
    }

    void Start()
    {
        canvasRect = GetComponent<RectTransform>();
        if (dashboard == null) dashboard = GetComponent<CanvasDashboard>();
        Build();
        if (GetComponent<DamagePanel>() == null) gameObject.AddComponent<DamagePanel>(); // the damage panel (2026-10-27)
        if (GetComponent<HudOverlay>() == null) gameObject.AddComponent<HudOverlay>(); // the HUD of the approved mockup (2026-10-27)
        if (GetComponent<DirectorOverlay>() == null) gameObject.AddComponent<DirectorOverlay>(); // F9, development only (WP14)
        if (GetComponent<PauseMenu>() == null) gameObject.AddComponent<PauseMenu>(); // Esc: resume, settings, main menu (2026-12-11)
        if (GetComponent<StudySessionView>() == null) gameObject.AddComponent<StudySessionView>(); // the practice run's end, the experimenter's exit (WP14)
        HudArt.Skin(bar);
        HudArt.Skin(info);
        HudArt.Skin(tipBox);
        HudArt.Skin(spareArea);
        MoveGameButtons();
    }

    // ------------------------------------------------------------------ building the UI

    private void Build()
    {
        bar = Rect("DeckBar", transform);
        bar.anchorMin = new Vector2(0f, 0f);
        bar.anchorMax = new Vector2(1f, 0f);
        bar.pivot = new Vector2(0.5f, 0f);
        bar.offsetMin = new Vector2(14f, 10f);
        // The controls at the bottom right are narrower than the shop panel was (HudOverlay).
        rightInset = 348f;
        bar.offsetMax = new Vector2(-rightInset, 10f + height);
        UiKit.Dress(bar.gameObject.AddComponent<Image>(), "Panel", PanelColor);
        bar.SetAsFirstSibling();

        // What the turn allows.
        movesLabel = Label(bar, "MOVES", 16, Dim, TextAlignmentOptions.TopLeft, new Vector2(16f, -10f), new Vector2(90f, 22f), true);
        movesValue = Label(bar, "", 30, Bright, TextAlignmentOptions.TopLeft, new Vector2(16f, -28f), new Vector2(60f, 36f), true);
        buyMove = Button(bar, "", new Vector2(84f, -30f), 150f, () => playerBuilder.BuyMove());
        wallsLabel = Label(bar, "WALL TILES", 16, Dim, TextAlignmentOptions.TopLeft, new Vector2(16f, -78f), new Vector2(120f, 22f), true);
        wallsValue = Label(bar, "", 30, Bright, TextAlignmentOptions.TopLeft, new Vector2(16f, -96f), new Vector2(60f, 36f), true);
        buyWalls = Button(bar, "", new Vector2(84f, -98f), 150f, () => playerBuilder.BuyWalls());
        wallsNote = Label(bar, "", 13, Dim, TextAlignmentOptions.TopLeft, new Vector2(16f, -140f), new Vector2(230f, 20f), false);
        coreText = Label(bar, "", 13, Gold, TextAlignmentOptions.TopLeft, new Vector2(16f, -160f), new Vector2(110f, 34f), false);
        confirmCore = Button(bar, "CORE STAYS", new Vector2(120f, -160f), 114f, () => playerBuilder.ConfirmCore());
        undoButton = Button(bar, "UNDO   ctrl+Z", new Vector2(16f, -14f), 218f, () => playerBuilder.Undo());
        redoButton = Button(bar, "REDO   ctrl+Y", new Vector2(16f, -54f), 218f, () => playerBuilder.Redo());
        // The last wave again, from its build phase, also when it was won (2026-10-24). Ctrl+Z takes it back.
        retryButton = Button(bar, "", new Vector2(16f, -94f), 218f, () => Host.RetryWave());

        benchArea = Rect("Bench", bar);
        benchArea.anchorMin = benchArea.anchorMax = new Vector2(0f, 1f);
        benchArea.pivot = new Vector2(0f, 1f);
        benchArea.anchoredPosition = new Vector2(256f, 0f);
        benchTitle = Label(benchArea, "BENCH", 16, Dim, TextAlignmentOptions.TopLeft, new Vector2(0f, -8f), new Vector2(700f, 22f), true);

        gearArea = Rect("Gear", bar);
        gearArea.anchorMin = gearArea.anchorMax = new Vector2(1f, 1f);
        gearArea.pivot = new Vector2(1f, 1f);
        gearArea.anchoredPosition = new Vector2(-12f, 0f);
        gearArea.sizeDelta = new Vector2(3f * (GearSlotWidth + 6f), height);

        buildArea = Rect("Build", bar);
        buildArea.anchorMin = buildArea.anchorMax = new Vector2(0f, 1f);
        buildArea.pivot = new Vector2(0f, 1f);
        buildArea.anchoredPosition = new Vector2(256f, 0f);
        buildArea.sizeDelta = new Vector2(144f + ItemsPerRow * (ItemWidth + 6f), height);
        for (int c = 0; c < Categories.Length; c++)
        {
            int which = c;
            Action button = Button(buildArea, Categories[c], new Vector2(0f, -32f - c * 38f), 136f, () => category = which);
            categoryIcons.Add(HudArt.AddIcon(button.root.transform, CategoryIcons[c], Bright, new Vector2(8f, -8f), 18f));
            button.label.rectTransform.offsetMin = new Vector2(32f, button.label.rectTransform.offsetMin.y);
            button.label.alignment = TextAlignmentOptions.Left;
            categoryButtons.Add(button);
        }
        for (int i = 0; i < 2 * ItemsPerRow; i++) items.Add(AddItem(i));
        buildArea.gameObject.SetActive(false);

        // The card that explains the tower under the mouse.
        info = Rect("TowerInfo", transform);
        info.anchorMin = info.anchorMax = new Vector2(0f, 0f);
        info.pivot = new Vector2(0f, 0f);
        info.anchoredPosition = new Vector2(14f, 18f + height);
        info.sizeDelta = new Vector2(330f, 308f);
        Image infoBack = info.gameObject.AddComponent<Image>();
        Leather(infoBack, new Color(0.04f, 0.06f, 0.1f, 0.94f));
        infoBack.raycastTarget = false;
        BuildInfoHeader();
        infoText = Label(info, "", 14, Bright, TextAlignmentOptions.TopLeft, new Vector2(14f, -156f), new Vector2(302f, 92f), false); // ends above the commands
        infoText.textWrappingMode = TextWrappingModes.Normal;
        infoText.richText = true;
        string[] gizmoNames = { "", "AIM", "MOVE", "" };
        string[] gizmoIcons = { "up", "target", "move", "gem" };
        for (int g = 0; g < gizmoNames.Length; g++)
        {
            int which = g;
            Action gizmo = Button(info, gizmoNames[g], new Vector2(8f + g * 79f, -262f), 74f, () => UseGizmo(which));
            HudArt.AddIcon(gizmo.root.transform, gizmoIcons[g], Bright, new Vector2(7f, -8f), 18f);
            gizmo.label.rectTransform.offsetMin = new Vector2(29f, gizmo.label.rectTransform.offsetMin.y);
            gizmo.label.alignment = TextAlignmentOptions.Left;
            gizmos.Add(gizmo);
        }
        info.gameObject.SetActive(false);

        // The tooltip of a build button, over the bar.
        tipBox = Rect("BuildTip", transform);
        tipBox.anchorMin = tipBox.anchorMax = new Vector2(0f, 0f);
        tipBox.pivot = new Vector2(0f, 0f);
        tipBox.sizeDelta = new Vector2(CardWidth, 150f);
        Image tipBack = tipBox.gameObject.AddComponent<Image>();
        Leather(tipBack, new Color(0.03f, 0.05f, 0.09f, 0.97f));
        tipBack.raycastTarget = false;
        BuildCard();
        tipText = Label(tipBox, "", 14, Bright, TextAlignmentOptions.TopLeft, new Vector2(14f, -72f), new Vector2(CardWidth - 28f, 200f), false);
        tipText.textWrappingMode = TextWrappingModes.Normal;
        tipText.richText = true;
        tipText.enableAutoSizing = false;
        tipText.overflowMode = TextOverflowModes.Overflow;
        tipBox.gameObject.SetActive(false);

        // Spare gear: pieces that came back and found the inventory full. Shown only then.
        spareArea = Rect("SpareGear", transform);
        spareArea.anchorMin = spareArea.anchorMax = new Vector2(0.5f, 0f);
        spareArea.pivot = new Vector2(0.5f, 0f);
        spareArea.anchoredPosition = new Vector2(-rightInset / 2f, 20f + height);
        spareArea.sizeDelta = new Vector2(760f, 150f);
        Leather(spareArea.gameObject.AddComponent<Image>(), new Color(0.16f, 0.1f, 0.04f, 0.96f));
        spareText = Label(spareArea, "", 17, Gold, TextAlignmentOptions.TopLeft, new Vector2(16f, -10f), new Vector2(730f, 44f), true);
        spareText.textWrappingMode = TextWrappingModes.Normal;
        spareArea.gameObject.SetActive(false);

        // What is being dragged, while the mouse is still over the HUD.
        dragIcon = Rect("DragIcon", transform);
        dragIcon.anchorMin = dragIcon.anchorMax = new Vector2(0.5f, 0.5f);
        dragIcon.sizeDelta = new Vector2(46f, 46f);
        dragImage = dragIcon.gameObject.AddComponent<Image>();
        dragImage.raycastTarget = false;
        dragIcon.gameObject.SetActive(false);
    }

    private static Image Kit(Image image, Vector2 at)
    {
        RectTransform r = image.rectTransform;
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(0f, 1f);
        r.anchoredPosition = at;
        return image;
    }

    private Item AddItem(int index)
    {
        var item = new Item();
        RectTransform root = Rect("Item " + (index + 1), buildArea);
        root.anchorMin = root.anchorMax = new Vector2(0f, 1f);
        root.pivot = new Vector2(0f, 1f);
        root.anchoredPosition = new Vector2(144f + (index % ItemsPerRow) * (ItemWidth + 6f), -32f - (index / ItemsPerRow) * (ItemHeight + 6f));
        root.sizeDelta = new Vector2(ItemWidth, ItemHeight);
        item.root = root.gameObject;
        item.outline = root.gameObject.AddComponent<Image>();
        item.outline.color = Edge;
        item.group = root.gameObject.AddComponent<CanvasGroup>();
        RectTransform inner = Rect("Fill", root);
        inner.anchorMin = Vector2.zero;
        inner.anchorMax = Vector2.one;
        inner.offsetMin = new Vector2(2f, 2f);
        inner.offsetMax = new Vector2(-2f, -2f);
        item.fill = inner.gameObject.AddComponent<Image>();
        item.fill.color = CardColor;
        item.fill.raycastTarget = false;
        RectTransform icon = Rect("Icon", root);
        icon.anchorMin = icon.anchorMax = new Vector2(0f, 1f);
        icon.pivot = new Vector2(0f, 1f);
        icon.anchoredPosition = new Vector2(6f, -9f);
        icon.sizeDelta = new Vector2(30f, 30f);
        item.icon = icon.gameObject.AddComponent<Image>();
        item.icon.raycastTarget = false;
        item.plain = HudArt.Rounded(8);
        item.icon.sprite = item.plain;
        item.icon.type = Image.Type.Simple;
        item.name = Label(root, "", 16, Bright, TextAlignmentOptions.TopLeft, new Vector2(62f, -9f), new Vector2(ItemWidth - 66f, 22f), true);
        item.gem = UiKit.Sprite("Icon_Ore") != null ? Kit(UiKit.Icon(root, "Ore", 18f), new Vector2(62f, -34f)) : HudArt.AddIcon(root, "gem", Gold, new Vector2(62f, -34f), 14f);
        item.price = Label(root, "", 17, Gold, TextAlignmentOptions.TopLeft, new Vector2(84f, -32f), new Vector2(54f, 22f), true);
        if (UiKit.Present) { UiKit.Dress(item.outline, "Card", Edge); item.fill.enabled = false; }
        item.note = Label(root, "", 11, Dim, TextAlignmentOptions.TopLeft, new Vector2(10f, -50f), new Vector2(ItemWidth - 16f, 18f), false);
        item.note.textWrappingMode = TextWrappingModes.Normal;
        Button button = root.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        button.onClick.AddListener(() => { if (item.onClick != null) item.onClick(); });
        return item;
    }

    // The Start, speed and pause buttons sat in the middle of the bottom edge, where the
    // bar is now: they go under the shop panel.
    private void MoveGameButtons()
    {
        if (dashboard == null || dashboard.startWaveButton == null) return;
        // The three sit in one group; the group moves, and the strip it sat on is hidden.
        var group = (RectTransform)dashboard.startWaveButton.transform.parent;
        Image strip = group.parent != null ? group.parent.GetComponent<Image>() : null;
        if (strip != null && group.parent != transform) strip.enabled = false;
        group.SetParent(transform, false);
        group.anchorMin = group.anchorMax = new Vector2(1f, 0f);
        group.pivot = new Vector2(0.5f, 0.5f);
        group.anchoredPosition = new Vector2(-rightInset / 2f + 7f, 100f);
    }

    private Slot AddSlot(DragCard.Kind kind, int index, RectTransform parent, Vector2 at, Vector2 size)
    {
        var slot = new Slot();
        RectTransform root = Rect(kind + " " + (index + 1), parent);
        root.anchorMin = root.anchorMax = new Vector2(0f, 1f);
        root.pivot = new Vector2(0f, 1f);
        root.anchoredPosition = at;
        root.sizeDelta = size;
        slot.outline = root.gameObject.AddComponent<Image>();
        slot.outline.color = Edge;
        RectTransform inner = Rect("Fill", root);
        inner.anchorMin = Vector2.zero;
        inner.anchorMax = Vector2.one;
        inner.offsetMin = new Vector2(2f, 2f);
        inner.offsetMax = new Vector2(-2f, -2f);
        slot.fill = inner.gameObject.AddComponent<Image>();
        slot.fill.color = CardColor;
        slot.fill.raycastTarget = false;
        if (UiKit.Present) { UiKit.Dress(slot.outline, "Slot", Edge); slot.fill.enabled = false; }

        bool big = kind == DragCard.Kind.Bench;
        RectTransform icon = Rect("Icon", root);
        icon.anchorMin = icon.anchorMax = new Vector2(0f, 1f);
        icon.pivot = new Vector2(0f, 1f);
        icon.anchoredPosition = big ? new Vector2(12f, -12f) : new Vector2(10f, -12f);
        icon.sizeDelta = big ? new Vector2(40f, 40f) : new Vector2(18f, 18f);
        slot.icon = icon.gameObject.AddComponent<Image>();
        slot.icon.raycastTarget = false;

        float w = size.x - 24f;
        if (big)
        {
            slot.name = Label(root, "", 21, Bright, TextAlignmentOptions.TopLeft, new Vector2(60f, -8f), new Vector2(w - 48f, 28f), true);
            slot.line1 = Label(root, "", 14, Dim, TextAlignmentOptions.TopLeft, new Vector2(60f, -34f), new Vector2(w - 48f, 20f), true);
            slot.line2 = Label(root, "", 14, Dim, TextAlignmentOptions.TopLeft, new Vector2(12f, -64f), new Vector2(w, 40f), false);
            slot.line3 = Label(root, "", 14, Dim, TextAlignmentOptions.TopLeft, new Vector2(12f, -112f), new Vector2(w, 40f), false);
            slot.line2.textWrappingMode = TextWrappingModes.Normal;
            slot.line3.textWrappingMode = TextWrappingModes.Normal;
        }
        else
        {
            slot.name = Label(root, "", 17, Bright, TextAlignmentOptions.TopLeft, new Vector2(34f, -8f), new Vector2(w - 20f, 24f), true);
            slot.line1 = Label(root, "", 13, Dim, TextAlignmentOptions.TopLeft, new Vector2(10f, -36f), new Vector2(w + 6f, 30f), false);
            slot.line1.textWrappingMode = TextWrappingModes.Normal;
        }

        slot.card = root.gameObject.AddComponent<DragCard>();
        slot.card.kind = kind;
        slot.card.slot = index;
        Wire(slot.card);
        return slot;
    }

    // Makes a HUD element behave as a card of this bar: click, drag off, hover. The shop
    // panel wires its own cards through this too.
    public void Wire(DragCard card)
    {
        card.Clicked = Click;
        card.DragBegan = BeginDrag;
        card.DragEnded = c => Drop();
        card.Entered = c => { if (c.kind == DragCard.Kind.Bench) hoverBench = c.slot; };
        card.Exited = c => { if (c.kind == DragCard.Kind.Bench && hoverBench == c.slot) hoverBench = -1; };
    }

    // ------------------------------------------------------------------ clicking and dragging

    private void Click(DragCard card)
    {
        switch (card.kind)
        {
            case DragCard.Kind.Bench: playerBuilder.ClickBench(card.slot); break;
            case DragCard.Kind.Gear: playerBuilder.ClickInventory(card.slot); break;
            case DragCard.Kind.Offer: playerBuilder.SelectOffer(card.slot); break;
            case DragCard.Kind.Spare: playerBuilder.ClickOverflow(card.slot); break;
        }
    }

    // Dragging something off the HUD is picking it up; where the mouse is let go is
    // where it is used.
    private void BeginDrag(DragCard card)
    {
        if (playerBuilder.IsBuildingBlocked) return;
        switch (card.kind)
        {
            case DragCard.Kind.Bench:
                if (playerBuilder.Benched(card.slot) == null) return;
                playerBuilder.PutDown();
                playerBuilder.ClickBench(card.slot);
                break;
            case DragCard.Kind.Gear:
                if (Host.State.GearInventory[card.slot] == TowerState.NoGear) return;
                playerBuilder.PutDown();
                playerBuilder.ClickInventory(card.slot);
                break;
            case DragCard.Kind.Spare:
                playerBuilder.PutDown();
                playerBuilder.ClickOverflow(card.slot);
                break;
            case DragCard.Kind.Offer:
                if (playerBuilder.Tool == BuildTool.Tower && playerBuilder.SelectedOffer == card.slot) break;
                playerBuilder.SelectOffer(card.slot);
                break;
        }
        Dragging = playerBuilder.Tool == BuildTool.Deploy || playerBuilder.Tool == BuildTool.EquipGear || playerBuilder.Tool == BuildTool.Tower;
    }

    // The mouse was let go: over a tile, the thing in the hand is used there; over a
    // bench or gear slot, there; anywhere else it goes back.
    public void Drop()
    {
        if (!Dragging) return;
        Dragging = false;

        Node tile = playerBuilder.NodeUnderPointer();
        DragCard target = CardUnderPointer();
        if (target != null && target.kind == DragCard.Kind.Bench) playerBuilder.ClickBench(target.slot);
        else if (target != null && target.kind == DragCard.Kind.Gear) playerBuilder.ClickInventory(target.slot);
        else if (target == null && tile != null && !PointerOverHud()) playerBuilder.UseToolAt(tile);

        if (playerBuilder.Tool == BuildTool.Deploy || playerBuilder.Tool == BuildTool.EquipGear || playerBuilder.Tool == BuildTool.Tower) playerBuilder.PutDown();
    }

    // The bench slot under the mouse, or -1 (PlayerBuilder asks when a tower dragged off
    // the board is let go).
    public int BenchSlotUnderPointer()
    {
        DragCard card = CardUnderPointer();
        return card != null && card.kind == DragCard.Kind.Bench ? card.slot : -1;
    }

    private DragCard CardUnderPointer()
    {
        if (EventSystem.current == null || Mouse.current == null) return null;
        var data = new PointerEventData(EventSystem.current) { position = Mouse.current.position.ReadValue() };
        hits.Clear();
        EventSystem.current.RaycastAll(data, hits);
        for (int i = 0; i < hits.Count; i++)
        {
            DragCard card = hits[i].gameObject.GetComponentInParent<DragCard>();
            if (card != null) return card;
        }
        return null;
    }

    private bool PointerOverHud()
    {
        if (EventSystem.current == null || Mouse.current == null) return false;
        var data = new PointerEventData(EventSystem.current) { position = Mouse.current.position.ReadValue() };
        hits.Clear();
        EventSystem.current.RaycastAll(data, hits);
        return hits.Count > 0;
    }

    // ------------------------------------------------------------------ every frame

    void Update()
    {
        if (bar == null || Host == null || playerBuilder == null) return;
        SimState state = Host.State;
        SimConfig config = Host.Config;

        // Moves and walls: only what this game has. Undo and redo take their place.
        bool moves = playerBuilder.MovesLimited;
        movesLabel.gameObject.SetActive(moves);
        movesValue.gameObject.SetActive(moves);
        bool undo = playerBuilder.UndoOn && !moves;
        // Hidden, not greyed, while there is nothing to take back or do again (the spec, 2026-12-11).
        bool canUndo = undo && playerBuilder.CanUndo, canRedo = undo && playerBuilder.CanRedo;
        if (undoButton.root.activeSelf != canUndo) undoButton.root.SetActive(canUndo);
        if (redoButton.root.activeSelf != canRedo) redoButton.root.SetActive(canRedo);
        // In a build phase it plays the last wave again; while a wave runs it restarts it from
        // its build phase (2026-10-27).
        bool again = false; // the HUD's wave buttons restart and replay waves now (HudOverlay)
        retryButton.root.SetActive(again);
        if (again) Set(retryButton.label, (playerBuilder.IsBuildPhase ? "PLAY WAVE " : "RESTART WAVE ") + Host.RetryWaveNumber + (playerBuilder.IsBuildPhase ? " AGAIN" : ""));
        bool freeMoves = !moves || playerBuilder.MovesAreFree;
        Set(movesValue, freeMoves ? "free" : state.MovesLeft.ToString());
        movesValue.color = freeMoves || state.MovesLeft > 0 ? Bright : Dim;
        bool moveSold = moves && !freeMoves && config.ExtraMovePrice >= 0f;
        buyMove.root.SetActive(moveSold);
        if (moveSold)
        {
            Set(buyMove.label, "+1 MOVE   " + Host.Sim.ExtraMovePrice.ToString("0.#"));
            Enable(buyMove, playerBuilder.CanBuyMove);
        }

        bool walls = playerBuilder.WallsFromStock;
        wallsLabel.gameObject.SetActive(walls);
        wallsValue.gameObject.SetActive(walls);
        Set(wallsValue, walls ? state.WallsLeft.ToString() : "");
        wallsValue.color = state.WallsLeft > 0 ? Bright : Dim;
        Set(wallsNote, !walls ? "" : config.FreeWallPickup ? "take any wall up again with SELL [X]" : "old walls you may still take up: " + state.RelaysLeft);
        bool wallSold = walls && config.WallPackSize > 0;
        buyWalls.root.SetActive(wallSold);
        if (wallSold)
        {
            Set(buyWalls.label, "+" + config.WallPackSize + " WALLS   " + config.WallPackPrice.ToString("0.#"));
            Enable(buyWalls, playerBuilder.CanBuyWalls);
        }

        bool choosing = playerBuilder.ChoosingCore;
        confirmCore.root.SetActive(false); // the banner over the board asks for the core now
        Set(coreText, "");

        // The bench: one card per slot.
        int count = state.Bench.Length;
        benchArea.gameObject.SetActive(count > 0);
        Set(benchTitle, playerBuilder.Tool == BuildTool.Tower ? (config.FeedDuplicates ? "BENCH   drop the card on a slot to keep it, or on a tower like it to merge" : "BENCH   drop the card on a slot to keep it for later")
                      : playerBuilder.Tool == BuildTool.Deploy ? "BENCH   drop it on a tile, or on a tower to change places"
                      : "BENCH   drag a tower onto the board");
        while (bench.Count < count) bench.Add(AddSlot(DragCard.Kind.Bench, bench.Count, benchArea, new Vector2(bench.Count * (BenchCardWidth + 8f), -32f), new Vector2(BenchCardWidth, height - 42f)));
        for (int i = 0; i < bench.Count; i++)
        {
            Slot slot = bench[i];
            TowerState tower = playerBuilder.Benched(i);
            bool inHand = playerBuilder.Tool == BuildTool.Deploy && playerBuilder.SelectedBench == i;
            Tint(slot.outline, inHand ? Teal : tower != null && tower.Rarity > 1 ? TowerView.ColorOfLevel(tower.Rarity) : Edge);
            slot.fill.color = inHand ? CardSelected : CardColor;
            slot.icon.enabled = tower != null;
            if (tower == null)
            {
                Set(slot.name, "");
                Set(slot.line1, "");
                Set(slot.line2, "empty");
                Set(slot.line3, "");
                continue;
            }
            slot.icon.color = TowerView.ColorOfTower(tower.Def);
            Set(slot.name, Title(tower.Def.Id));
            Set(slot.line1, TowerView.LevelName(tower.Rarity));
            slot.line1.color = TowerView.ColorOfLevel(tower.Rarity);
            Set(slot.line2, tower.Def.DamageType.ToString().ToLowerInvariant() + "  ·  range " + tower.RangeTiles.ToString("0.#") + "\n" + (tower.CanHitFlying ? "hits flyers" : "ground only"));
            Set(slot.line3, GearLine(tower));
        }

        // The gear inventory.
        int pieces = state.GearInventory.Length;
        gearArea.gameObject.SetActive(pieces > 0);
        while (gear.Count < pieces)
        {
            int i = gear.Count;
            gear.Add(AddSlot(DragCard.Kind.Gear, i, gearArea, new Vector2((i % 3) * (GearSlotWidth + 6f), -32f - (i / 3) * (GearSlotHeight + 6f)), new Vector2(GearSlotWidth, GearSlotHeight)));
        }
        for (int i = 0; i < gear.Count; i++)
        {
            Slot slot = gear[i];
            int piece = i < pieces ? state.GearInventory[i] : TowerState.NoGear;
            bool inHand = playerBuilder.Tool == BuildTool.EquipGear && playerBuilder.SelectedInventory == i;
            Tint(slot.outline, inHand ? Teal : Edge);
            slot.fill.color = inHand ? CardSelected : CardColor;
            slot.icon.enabled = piece != TowerState.NoGear;
            if (piece == TowerState.NoGear)
            {
                Set(slot.name, "");
                Set(slot.line1, "empty");
                continue;
            }
            GearDef def = Host.Sim.GearLibrary[piece];
            slot.icon.color = TowerView.ColorOfGear(piece);
            Set(slot.name, Title(def.Id));
            Set(slot.line1, def.Label);
        }

        bool menu = playerBuilder.BuildMenu;
        if (buildArea.gameObject.activeSelf != menu) buildArea.gameObject.SetActive(menu);
        if (menu) UpdateBuild(state, config);

        UpdateSpare(state);
        UpdateInfo();
        UpdateDragIcon();
    }

    // ------------------------------------------------------------------ the build section

    private void UpdateBuild(SimState state, SimConfig config)
    {
        // The tabs had the keys 1 to 4, which also set the game speed (GameSpeedController), so one
        // press did both (GDD question 23). The student, 2026-11-24: speed keeps 1 to 3 and the
        // tabs have no keys; they are clicked.
        for (int c = 0; c < categoryButtons.Count; c++)
        {
            bool on = c == category;
            if (UiKit.Present)
            {
                Sprite tab = UiKit.Sprite(on ? "TabActive" : "Tab");
                if (categoryButtons[c].outline.sprite != tab) categoryButtons[c].outline.sprite = tab;
                categoryButtons[c].label.color = on ? UiKit.Ink : UiKit.Cream;
                categoryIcons[c].color = on ? UiKit.Ink : UiKit.Cream;
            }
            else
            {
                categoryButtons[c].outline.color = on ? Teal : Edge;
                categoryButtons[c].label.color = on ? Bright : Dim;
            }
        }

        float ore = state.BuildBudget;
        int n = 0;
        switch (category)
        {
            case 1:
                TowerDef[] roster = Host.Sim.TowerLibrary;
                for (int i = 0; i < roster.Length && n < items.Count; i++)
                {
                    int index = i;
                    TowerDef def = roster[i];
                    if (def.PowerCapacity > 0) continue; // power towers are under ECONOMY
                    bool unlocked = playerBuilder.TowerUnlocked(i);
                    Fill(items[n++], Title(def.Id), def.Cost.ToString(), unlocked ? Tags(def) : "research tier " + def.Tier,
                         TowerView.ColorOfTower(def), unlocked, unlocked && ore >= def.Cost,
                         playerBuilder.Tool == BuildTool.Tower && playerBuilder.SelectedMenuTower == i, () => playerBuilder.SelectMenuTower(index));
                    items[n - 1].tip = TowerCard(def, unlocked);
                    items[n - 1].def = def;
                    Picture(items[n - 1], UiKit.Portrait(def.Id));
                }
                break;
            case 2:
                if (playerBuilder.HasDeposits)
                    Fill(items[n++], "Collector", config.CollectorPrice.ToString("0.#"), "on an ore deposit: +2 to +4 a wave  [C]",
                         PlayerBuilder.CollectorColor, true, ore >= config.CollectorPrice, playerBuilder.Tool == BuildTool.Collector, () => playerBuilder.SelectCollector());
                if (playerBuilder.HasDeposits) Picture(items[n - 1], UiKit.Portrait("collector"));
                // Power towers (the pylon): what they are for is the economy's outposts.
                TowerDef[] all = Host.Sim.TowerLibrary;
                for (int i = 0; i < all.Length && n < items.Count; i++)
                {
                    if (all[i].PowerCapacity <= 0) continue;
                    int index = i;
                    TowerDef def = all[i];
                    bool open = playerBuilder.TowerUnlocked(i);
                    Fill(items[n++], Title(def.Id), def.Cost.ToString(), open ? Tags(def) : "research tier " + def.Tier, TowerView.ColorOfTower(def), open, open && ore >= def.Cost,
                         playerBuilder.Tool == BuildTool.Tower && playerBuilder.SelectedMenuTower == i, () => playerBuilder.SelectMenuTower(index));
                    items[n - 1].tip = TowerCard(def, open);
                    items[n - 1].def = def;
                    Picture(items[n - 1], UiKit.Portrait(def.Id));
                }
                float research = Host.Sim.ResearchPrice;
                Fill(items[n++], research < 0f ? "Researched" : "Research " + (state.ResearchLevel + 1), research < 0f ? "" : research.ToString("0.#"),
                     research < 0f ? "every tier is open" : "unlocks " + Unlocks(state.ResearchLevel + 1),
                     Teal, research >= 0f, research >= 0f && ore >= research, false, () => playerBuilder.Research());
                Picture(items[n - 1], UiKit.Sprite("Icon_Research" + Mathf.Clamp(state.ResearchLevel + 1, 1, 3)));
                Fill(items[n++], "Repair core", config.RepairPrice.ToString("0.#"), "+" + config.HealCardAmount + " HP  (" + state.CoreHp + " / " + config.CoreMaxHp + ")",
                     Teal, true, playerBuilder.CanRepair, false, () => playerBuilder.RepairCore());
                Picture(items[n - 1], UiKit.Sprite("Icon_Repair"));
                break;
            default:
                if (playerBuilder.UpgradesOn)
                {
                    Fill(items[n++], "Upgrade  [U]", "", "choose a buff; rare, then epic", Teal, true, playerBuilder.IsBuildPhase, playerBuilder.Tool == BuildTool.Upgrade, () => playerBuilder.SelectUpgrade());
                    Picture(items[n - 1], UiKit.Sprite("Icon_Upgrade"));
                }
                if (playerBuilder.TargetingOn)
                {
                    Fill(items[n++], "Target  [T]", "", "which enemy a tower shoots", Teal, true, true, playerBuilder.Tool == BuildTool.Target, () => playerBuilder.SelectTarget());
                    Picture(items[n - 1], UiKit.Sprite("Icon_Target"));
                }
                GearDef[] gear = Host.Sim.GearLibrary;
                bool room = System.Array.IndexOf(state.GearInventory, TowerState.NoGear) >= 0;
                for (int g = 0; g < gear.Length && n < items.Count; g++)
                {
                    if (!gear[g].OnSale(config)) continue;
                    int piece = g;
                    bool unlocked = config.ResearchUnlocksUpgrades || gear[g].Tier <= state.ResearchLevel;
                    Fill(items[n++], Title(gear[g].Id), Host.Sim.CraftPrice(g).ToString(), !unlocked ? "research tier " + gear[g].Tier : !room ? "inventory full" : gear[g].Label,
                         TowerView.ColorOfGear(g), unlocked, unlocked && room && ore >= Host.Sim.CraftPrice(g), false, () => playerBuilder.CraftGear(piece));
                    items[n - 1].tip = gear[g].Label
                                       + (unlocked ? "\n<color=#94a3b8>click: into the inventory, then drag it onto a tower</color>" : "\n<color=#f87171>needs research tier " + gear[g].Tier + "</color>");
                }
                break;
            case 0:
                if (config.WallTiers)
                {
                    // Three walls (2026-10-28): dearer is tougher to walk through and to chew.
                    string[] names = { "Wall  [Q]", "Stone wall", "Fort wall" };
                    string[] notes = { "plain; towers stand on walls", "twice as tough", "the toughest" };
                    Color[] colors = { playerBuilder.wallColor, PlayerBuilder.StoneColor, PlayerBuilder.FortColor };
                    int[] prices = { Host.State.Bag.CurrentShape != null ? Host.State.Bag.CurrentShape.BuildCost : 1, config.StoneWallCost, config.FortWallCost };
                    for (int t = 0; t < 3; t++)
                    {
                        int tier = t;
                        Fill(items[n++], names[t], prices[t].ToString(), notes[t], colors[t], true, ore >= prices[t], playerBuilder.Tool == BuildTool.Wall && playerBuilder.WallTier == t, () => playerBuilder.SelectWall(tier));
                        Picture(items[n - 1], UiKit.Portrait(t == 0 ? "wall" : t == 1 ? "stone" : "fort"));
                    }
                }
                else Fill(items[n++], "Wall  [Q]", playerBuilder.WallPrice > 0 ? playerBuilder.WallPrice.ToString() : "", "click or drag; towers stand on walls", playerBuilder.wallColor, true, true, playerBuilder.Tool == BuildTool.Wall, () => playerBuilder.SelectWall());
                Fill(items[n++], "Sell  [X]", "", "half back; takes walls up", Teal, true, playerBuilder.MaySell, playerBuilder.Tool == BuildTool.Sell, () => playerBuilder.SelectSell());
                Picture(items[n - 1], UiKit.Sprite("Icon_Sell"));
                Fill(items[n++], "Move  [M]", "", "a tower to another wall or rock", Teal, true, playerBuilder.MayMoveTower, playerBuilder.Tool == BuildTool.MoveTower, () => playerBuilder.SelectMoveTower());
                Picture(items[n - 1], UiKit.Sprite("Icon_Move"));
                break;
        }
        for (int i = 0; i < n; i++) ApplyPicture(items[i]);
        for (int i = n; i < items.Count; i++) if (items[i].root.activeSelf) items[i].root.SetActive(false);

        // The button under the mouse explains itself, over the bar.
        Item hovered = null;
        if (Mouse.current != null)
        {
            Vector2 mouse = Mouse.current.position.ReadValue();
            for (int i = 0; i < n; i++)
                if (RectTransformUtility.RectangleContainsScreenPoint((RectTransform)items[i].root.transform, mouse, null)) hovered = items[i];
            if (hovered != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, mouse, null, out Vector2 local))
            {
                ShowCard(hovered);
                Vector2 corner = local + canvasRect.rect.size / 2f;
                tipBox.anchoredPosition = new Vector2(Mathf.Min(corner.x - 40f, canvasRect.rect.width - CardWidth - 20f), 18f + height);
            }
        }
        bool tipShown = hovered != null;
        if (tipBox.gameObject.activeSelf != tipShown) tipBox.gameObject.SetActive(tipShown);
    }

    // One button of the build section: what it is, its price, a line about it.
    private void Fill(Item item, string name, string price, string note, Color icon, bool open, bool affordable, bool selected, System.Action onClick)
    {
        if (!item.root.activeSelf) item.root.SetActive(true);
        Set(item.name, name);
        Set(item.price, price);
        // The tile shows colour, name and price; the line about it is on its card (2026-10-28).
        Set(item.note, "");
        item.title = name;
        item.cost = price;
        item.color = icon;
        item.def = null;
        item.noteText = open ? note : "<color=#f87171>" + note + "</color>";
        item.icon.color = icon;
        item.picture = null;   // Picture() may set it; ApplyPicture shows it after the switch
        if (item.gem.gameObject.activeSelf != (price.Length > 0)) item.gem.gameObject.SetActive(price.Length > 0);
        if (UiKit.Present)
        {
            // Parchment cards: ink text, a dark amber price, red when it cannot be paid; a card
            // that cannot be bought now is dimmed (the spec), a locked one more so.
            Color priceColor = !open ? CardDim : affordable ? new Color(0.55f, 0.35f, 0.04f) : new Color(0.72f, 0.16f, 0.1f);
            item.gem.color = open && affordable ? Color.white : new Color(1f, 1f, 1f, 0.5f);   // the ore nugget keeps its own gold
            item.price.color = priceColor;
            item.name.color = UiKit.Ink;
            item.group.alpha = !open ? 0.45f : affordable ? 1f : 0.7f;
            Sprite card = UiKit.Sprite(selected ? "CardActive" : "Card");
            if (item.outline.sprite != card) item.outline.sprite = card;
            if (item.fill.enabled) item.fill.enabled = false;
        }
        else
        {
            item.gem.color = !open ? Dim : affordable ? Gold : new Color(0.97f, 0.44f, 0.44f, 1f);
            item.price.color = !open ? Dim : affordable ? Gold : new Color(0.97f, 0.44f, 0.44f, 1f);
            item.group.alpha = open ? 1f : 0.45f;
            item.outline.color = selected ? Teal : Edge;
            item.fill.color = selected ? CardSelected : CardColor;
        }
        item.onClick = onClick;
        item.tip = null;
    }

    // A card's picture: the model's portrait or the kit's icon, in place of the colour square.
    private static readonly Color CardDim = new Color(0.45f, 0.38f, 0.3f, 1f);
    private static void Picture(Item item, Sprite picture) { item.picture = picture; }

    private static void ApplyPicture(Item item)
    {
        Sprite s = item.picture != null ? item.picture : item.plain;
        if (item.icon.sprite != s) item.icon.sprite = s;
        if (item.picture != null) item.icon.color = Color.white;
        item.icon.preserveAspect = item.picture != null;
        float size = item.picture != null ? 52f : 30f;
        if (!Mathf.Approximately(item.icon.rectTransform.sizeDelta.x, size)) item.icon.rectTransform.sizeDelta = new Vector2(size, size);
    }

    // --- the card of a build button (2026-10-28, the student: hovering a button should show the
    // thing's card, so the buttons can be plain) ---
    private const float CardWidth = 360f;
    private Image cardFace;
    private TextMeshProUGUI cardName, cardCost;
    private Image cardGem;
    private GameObject cardStats;
    private readonly Image[] cardFill = new Image[3];
    private readonly TextMeshProUGUI[] cardValue = new TextMeshProUGUI[3];
    private const float CardBar = 190f;

    private void BuildCard()
    {
        RectTransform back = Rect("Portrait", tipBox);
        back.anchorMin = back.anchorMax = back.pivot = new Vector2(0f, 1f);
        back.anchoredPosition = new Vector2(14f, -14f);
        back.sizeDelta = new Vector2(46f, 46f);
        Image b = back.gameObject.AddComponent<Image>();
        b.color = HudOverlay.Ink;
        b.raycastTarget = false;
        RectTransform face = Rect("Face", back);
        face.anchorMin = face.anchorMax = face.pivot = new Vector2(0.5f, 0.5f);
        face.sizeDelta = new Vector2(26f, 26f);
        cardFace = face.gameObject.AddComponent<Image>();
        cardFace.raycastTarget = false;
        cardName = Label(tipBox, "", 22, Bright, TextAlignmentOptions.TopLeft, new Vector2(72f, -12f), new Vector2(CardWidth - 86f, 28f), true);
        cardGem = HudArt.AddIcon(tipBox, "gem", Gold, new Vector2(73f, -43f), 14f);
        cardCost = Label(tipBox, "", 16, Gold, TextAlignmentOptions.TopLeft, new Vector2(91f, -39f), new Vector2(200f, 22f), true);

        RectTransform stats = Rect("Stats", tipBox);
        stats.anchorMin = stats.anchorMax = stats.pivot = new Vector2(0f, 1f);
        stats.anchoredPosition = new Vector2(14f, -72f);
        stats.sizeDelta = new Vector2(CardWidth - 28f, 76f);
        cardStats = stats.gameObject;
        string[] icons = { "sword", "clock", "range" };
        for (int i = 0; i < 3; i++)
        {
            float y = -i * 24f;
            HudArt.AddIcon(stats, icons[i], Dim, new Vector2(0f, y), 18f);
            RectTransform track = Rect("Track", stats);
            track.anchorMin = track.anchorMax = track.pivot = new Vector2(0f, 1f);
            track.anchoredPosition = new Vector2(28f, y - 6f);
            track.sizeDelta = new Vector2(CardBar, 6f);
            Image t = track.gameObject.AddComponent<Image>();
            t.color = HudOverlay.Track;
            t.raycastTarget = false;
            RectTransform fill = Rect("Fill", track);
            fill.anchorMin = fill.anchorMax = fill.pivot = new Vector2(0f, 1f);
            fill.anchoredPosition = Vector2.zero;
            fill.sizeDelta = new Vector2(0f, 6f);
            cardFill[i] = fill.gameObject.AddComponent<Image>();
            cardFill[i].raycastTarget = false;
            cardValue[i] = Label(stats, "", 13, Bright, TextAlignmentOptions.TopRight, new Vector2(CardBar - 10f, y), new Vector2(112f, 20f), true);
        }
    }

    private void ShowCard(Item item)
    {
        ShowFace(cardFace, item.picture, item.color, 26f);
        Set(cardName, item.title ?? "");
        bool priced = !string.IsNullOrEmpty(item.cost);
        if (cardGem.gameObject.activeSelf != priced) cardGem.gameObject.SetActive(priced);
        Set(cardCost, priced ? item.cost + " ore" : "");
        bool stats = item.def != null && item.def.PowerCapacity == 0;
        if (cardStats.activeSelf != stats) cardStats.SetActive(stats);
        if (stats)
        {
            TowerDef d = item.def;
            float rate = 50f / Mathf.Max(1, d.FireIntervalTicks);
            // The first bar is damage a SECOND (2026-10-28, the student: a slow tower should not show a
            // full bar for one big hit); the number beside it gives the hit and the second.
            float dps = d.Damage * d.Targets * rate;
            float[] share = { dps / 30f, rate / 10f, d.RangeTiles / 9f };
            string[] text = { d.Damage.ToString("0.#") + (d.Targets > 1 ? "\u00d7" + d.Targets : "") + "  \u00b7  " + dps.ToString("0.#") + "/s", rate.ToString("0.#") + "/s", d.RangeTiles.ToString("0.#") };
            for (int i = 0; i < 3; i++)
            {
                cardFill[i].rectTransform.sizeDelta = new Vector2(CardBar * Mathf.Clamp01(share[i]), 6f);
                cardFill[i].color = item.color;
                Set(cardValue[i], text[i]);
            }
        }
        string body = !string.IsNullOrEmpty(item.tip) ? item.tip : item.noteText ?? "";
        Set(tipText, body);
        float top = stats ? 148f : 72f;
        tipText.rectTransform.anchoredPosition = new Vector2(14f, -top);
        float textHeight = body.Length > 0 ? tipText.GetPreferredValues(body, CardWidth - 28f, 0f).y : 0f;
        tipBox.sizeDelta = new Vector2(CardWidth, top + textHeight + 14f);
    }

    // A tower's card under its stat bars: what else it does, its three paths, how to place it.
    private string TowerCard(TowerDef d, bool unlocked)
    {
        var t = new System.Text.StringBuilder();
        var traits = new List<string>();
        if (d.PowerCapacity > 0)
        {
            traits.Add("powers " + d.PowerCapacity + " towers within " + d.PowerRadius.ToString("0.#") + " tiles");
            traits.Add("no attack");
            if (Host.Config.PylonCoreKeepOut > 0f) traits.Add("not within " + Host.Config.PylonCoreKeepOut.ToString("0.#") + " of the core");
        }
        else
        {
            traits.Add(d.DamageType.ToString().ToLowerInvariant());
            traits.Add(d.CanHitFlying ? "hits flyers" : "ground only");
            if (d.SplashRadiusTiles > 0f) traits.Add("splash " + d.SplashRadiusTiles.ToString("0.##"));
            if (d.SlowTicks > 0) traits.Add("slows to " + (d.SlowFactor * 100f).ToString("0") + "%");
        }
        t.Append("<color=#cbd5e1>").Append(string.Join("  \u00b7  ", traits)).Append("</color>");
        TowerLevelMod[] list = TowerUpgradeChoices.For(d);
        if (playerBuilder.UpgradesOn && list.Length > 0 && TowerUpgradeChoices.HasPaths(d))
        {
            t.Append("\n\n<color=#94a3b8><size=12>UPGRADE PATHS</size></color>");
            for (int i = 0; i + 1 < list.Length; i += 2)
                t.Append("\n<b>").Append(list[i].PathName).Append("</b>  <color=#cbd5e1>").Append(Effect(list[i].Label))
                 .Append("</color> <color=#94a3b8>\u2192</color> <color=#cbd5e1>").Append(Effect(list[i + 1].Label)).Append("</color>");
        }
        t.Append(unlocked ? "\n\n<color=#94a3b8>click, then a wall or a rock</color>" : "\n\n<color=#f87171>needs research tier " + d.Tier + "</color>");
        return t.ToString();
    }

    // "Volley: shoots 2 enemies" -> "shoots 2 enemies": the path's name says the rest.
    private static string Effect(string label)
    {
        if (string.IsNullOrEmpty(label)) return "";
        int colon = label.IndexOf(": ");
        return colon > 0 ? label.Substring(colon + 2) : label;
    }

    private static string TowerTip(TowerDef d, bool unlocked)
    {
        float perSecond = d.Damage * d.Targets * 50f / Mathf.Max(1, d.FireIntervalTicks);
        var t = new System.Text.StringBuilder();
        t.Append("<b>").Append(Title(d.Id)).Append("</b>   ").Append(d.Cost).Append(" ore\n");
        if (d.PowerCapacity > 0)
        {
            t.Append("powers up to ").Append(d.PowerCapacity).Append(" towers within ").Append(d.PowerRadius.ToString("0.#")).Append(" tiles\nno attack of its own");
            t.Append(unlocked ? "\n<color=#94a3b8>click, then a wall or a rock</color>" : "\n<color=#f87171>needs research tier " + d.Tier + "</color>");
            return t.ToString();
        }
        t.Append(d.DamageType.ToString().ToLowerInvariant()).Append(": ").Append(d.Damage.ToString("0.#")).Append(" every ").Append((d.FireIntervalTicks / 50f).ToString("0.##"))
         .Append(" s (").Append(perSecond.ToString("0.#")).Append("/s)\nrange ").Append(d.RangeTiles.ToString("0.#"));
        if (d.SplashRadiusTiles > 0f) t.Append("  \u00b7  splash ").Append(d.SplashRadiusTiles.ToString("0.##"));
        if (d.SlowTicks > 0) t.Append("  \u00b7  slows to ").Append((d.SlowFactor * 100f).ToString("0")).Append("%");
        t.Append(d.CanHitFlying ? "\nhits flyers" : "\nground only");
        t.Append(unlocked ? "\n<color=#94a3b8>click, then a wall or a rock</color>" : "\n<color=#f87171>needs research tier " + d.Tier + "</color>");
        return t.ToString();
    }

    private static string Tags(TowerDef def)
    {
        if (def.PowerCapacity > 0) return "powers " + def.PowerCapacity + " towers  \u00b7  reach " + def.PowerRadius.ToString("0.#");
        return def.DamageType.ToString().ToLowerInvariant() + "  \u00b7  range " + def.RangeTiles.ToString("0.#")
               + (def.SplashRadiusTiles > 0f ? "  \u00b7  splash" : "") + (def.CanHitFlying ? "  \u00b7  hits flyers" : "");
    }

    // What a research tier opens, by name.
    private string Unlocks(int tier)
    {
        var names = new List<string>();
        if (Host.Config.ResearchUnlocksUpgrades) names.Add(tier == 2 ? "first upgrades" : "second upgrades");
        else foreach (TowerDef t in Host.Sim.TowerLibrary) if (t.Tier == tier) names.Add(t.Id);
        if (!Host.Config.ResearchUnlocksUpgrades) foreach (GearDef g in Host.Sim.GearLibrary) if (g.Tier == tier && g.OnSale(Host.Config)) names.Add(g.Id);
        return string.Join(", ", names);
    }

    private void UpdateSpare(SimState state)
    {
        int count = state.GearOverflow.Count;
        if (spareArea.gameObject.activeSelf != (count > 0)) spareArea.gameObject.SetActive(count > 0);
        if (count == 0) return;

        Set(spareText, "SPARE GEAR: your inventory is full. Drag each piece onto a tower with a free slot, or sell it. No wave starts until this is done.");
        while (spare.Count < count)
        {
            int i = spare.Count;
            spare.Add(AddSlot(DragCard.Kind.Spare, i, spareArea, new Vector2(16f + i * 236f, -62f), new Vector2(GearSlotWidth, GearSlotHeight)));
            spareSell.Add(Button(spareArea, "", new Vector2(16f + i * 236f, -62f - GearSlotHeight + 34f), GearSlotWidth, () => playerBuilder.SellOverflow(i)));
            RectTransform sellRect = (RectTransform)spareSell[i].root.transform;
            sellRect.anchoredPosition = new Vector2(16f + i * 236f + GearSlotWidth + 4f, -62f);
            sellRect.sizeDelta = new Vector2(84f, GearSlotHeight);
        }
        for (int i = 0; i < spare.Count; i++)
        {
            bool on = i < count && i < 3; // three at a time; the rest follow as these are dealt with
            spare[i].card.gameObject.SetActive(on);
            spareSell[i].root.SetActive(on);
            if (!on) continue;
            GearDef def = Host.Sim.GearLibrary[state.GearOverflow[i]];
            bool inHand = playerBuilder.Tool == BuildTool.EquipGear && playerBuilder.SelectedOverflow == i;
            Tint(spare[i].outline, inHand ? Teal : Edge);
            spare[i].icon.color = TowerView.ColorOfGear(state.GearOverflow[i]);
            Set(spare[i].name, Title(def.Id));
            Set(spare[i].line1, def.Label);
            Set(spareSell[i].label, "SELL +" + (def.Price * Host.Config.SellRefund).ToString("0.#"));
        }
    }

    // The inspect pane: what is selected, with its commands; with nothing selected, the
    // tower under the mouse (or on the bench), to read.
    private void UpdateInfo()
    {
        TowerState tower = playerBuilder.SelectedTower;
        bool selected = playerBuilder.Selected != null;
        if (!selected) tower = hoverBench >= 0 ? playerBuilder.Benched(hoverBench) : playerBuilder.TowerAt(playerBuilder.HoverNode);
        bool show = (tower != null || selected) && !Dragging;
        if (info.gameObject.activeSelf != show) info.gameObject.SetActive(show);
        if (!show) return;
        if (tower != null)
        {
            ShowHeader(Title(tower.Def.Id), TowerView.ColorOfTower(tower.Def), tower.Rarity, PathName(tower));
            ShowStats(tower);
            Set(infoText, Detail(tower));
        }
        else if (playerBuilder.SelectedIsCollector) { ShowHeader("Collector", PlayerBuilder.CollectorColor, 0, "outpost"); ShowStats(null); Set(infoText, DescribeCollector()); }
        else if (playerBuilder.SelectedIsCore) { ShowHeader("Core", Teal, 0, "lose it and the game is over"); ShowStats(null); Set(infoText, DescribeCore()); }

        // The commands, for what is selected only.
        bool towerSel = selected && playerBuilder.SelectedTower != null;
        bool collectorSel = selected && playerBuilder.SelectedIsCollector;
        bool[] shown = { towerSel && playerBuilder.UpgradesOn, towerSel && playerBuilder.TargetingOn, towerSel, towerSel || collectorSel };
        bool[] usable = { towerSel && playerBuilder.CanUpgrade(playerBuilder.SelectedTower), true, playerBuilder.MayMoveTower, playerBuilder.MaySell };
        for (int g = 0; g < gizmos.Count; g++)
        {
            if (gizmos[g].root.activeSelf != shown[g]) gizmos[g].root.SetActive(shown[g]);
            if (shown[g]) Enable(gizmos[g], usable[g]);
        }
        if (towerSel && playerBuilder.UpgradesOn)
            Set(gizmos[0].label, !playerBuilder.HasUpgradeLeft(playerBuilder.SelectedTower) ? "MAX" : playerBuilder.UpgradeNeedsResearch(playerBuilder.SelectedTower) ? "T" + (playerBuilder.SelectedTower.UpgradeCount + 2) : playerBuilder.UpgradeCostFor(playerBuilder.SelectedTower).ToString("0.#"));
        if (towerSel || collectorSel)
        {
            float back = towerSel ? playerBuilder.SelectedTower.PricePaid * Host.Sim.TowerRefundShare(Host.State, playerBuilder.SelectedTower)
                                  : Host.Config.CollectorPrice * Host.Sim.CollectorRefundShare(Host.State, new Thesis.Core.TileCoord(playerBuilder.Selected.gridX, playerBuilder.Selected.gridY));
            Set(gizmos[3].label, "+" + back.ToString("0.#"));
        }
    }

    private void UseGizmo(int which)
    {
        switch (which)
        {
            case 0: playerBuilder.UpgradeSelected(); break;
            case 1: playerBuilder.TargetSelected(); break;
            case 2: playerBuilder.MoveSelected(); break;
            default: playerBuilder.SellSelected(); break;
        }
    }

    private string DescribeCollector()
    {
        Node n = playerBuilder.Selected;
        int d = Host.Map.DepositAt(new Thesis.Core.TileCoord(n.gridX, n.gridY));
        int yield = d >= 0 ? Host.Map.Deposits[d].Yield : 0;
        bool beacon = Simulation.NearBeacon(Host.State, new Thesis.Core.TileCoord(n.gridX, n.gridY));
        var text = new System.Text.StringBuilder();
        text.Append("+").Append(yield + (beacon ? 1 : 0)).Append(" ore after every wave it survives").Append(beacon ? " (a beacon adds 1)" : "").Append('\n');
        int left = Host.Sim.DepositLeft(Host.State, d);
        if (left >= 0) text.Append(left > 0 ? "<color=#fbbf24>" + left + " ore left in the deposit</color>\n" : "<color=#f87171>the deposit is empty: sell it</color>\n");
        if (playerBuilder.PowerRule)
            text.Append("powers up to ").Append(Host.Config.CollectorPowerCapacity).Append(" towers on the gold tiles\n");
        text.Append("<color=#94a3b8>raiders come for it; destroyed, it pays half its price back</color>");
        return text.ToString();
    }

    private string DescribeCore()
    {
        var text = new System.Text.StringBuilder();
        text.Append("health ").Append(Host.State.CoreHp).Append(" / ").Append(Host.Config.CoreMaxHp).Append('\n');
        text.Append("+").Append(Host.Config.StipendPerWave).Append(" ore after every wave\n");
        if (playerBuilder.PowerRule)
            text.Append("powers up to ").Append(Host.Config.CorePowerCapacity).Append(" towers on the gold tiles\n");
        return text.ToString();
    }

    // --- the inspect pane's header and stat bars (2026-10-27, the approved mockup) ---
    private Image portrait, portraitBack;
    private TextMeshProUGUI infoName, infoRarity;
    private readonly Image[] pips = new Image[3];
    private GameObject statsRoot;
    private readonly Image[] statFill = new Image[3];
    private readonly TextMeshProUGUI[] statValue = new TextMeshProUGUI[3];
    private const float StatBar = 166f;

    private void BuildInfoHeader()
    {
        RectTransform back = Rect("Portrait", info);
        back.anchorMin = back.anchorMax = back.pivot = new Vector2(0f, 1f);
        back.anchoredPosition = new Vector2(14f, -14f);
        back.sizeDelta = new Vector2(52f, 52f);
        portraitBack = back.gameObject.AddComponent<Image>();
        portraitBack.color = HudOverlay.Ink;
        portraitBack.raycastTarget = false;
        RectTransform face = Rect("Face", back);
        face.anchorMin = face.anchorMax = face.pivot = new Vector2(0.5f, 0.5f);
        face.sizeDelta = new Vector2(28f, 28f);
        portrait = face.gameObject.AddComponent<Image>();
        portrait.raycastTarget = false;
        infoName = Label(info, "", 24, Bright, TextAlignmentOptions.TopLeft, new Vector2(78f, -12f), new Vector2(240f, 30f), true);
        for (int i = 0; i < 3; i++) pips[i] = HudArt.AddIcon(info, "dot", Teal, new Vector2(80f + i * 15f, -46f), 11f);
        infoRarity = Label(info, "", 14, Dim, TextAlignmentOptions.TopLeft, new Vector2(128f, -41f), new Vector2(190f, 20f), false);

        statsRoot = Rect("Stats", info).gameObject;
        RectTransform stats = (RectTransform)statsRoot.transform;
        stats.anchorMin = stats.anchorMax = stats.pivot = new Vector2(0f, 1f);
        stats.anchoredPosition = new Vector2(14f, -78f);
        stats.sizeDelta = new Vector2(302f, 76f);
        string[] icons = { "sword", "clock", "range" };
        for (int i = 0; i < 3; i++)
        {
            float y = -i * 25f;
            HudArt.AddIcon(stats, icons[i], Dim, new Vector2(0f, y), 18f);
            RectTransform track = Rect("Track", stats);
            track.anchorMin = track.anchorMax = track.pivot = new Vector2(0f, 1f);
            track.anchoredPosition = new Vector2(28f, y - 6f);
            track.sizeDelta = new Vector2(StatBar, 6f);
            Image t = track.gameObject.AddComponent<Image>();
            t.color = HudOverlay.Track;
            t.raycastTarget = false;
            RectTransform fill = Rect("Fill", track);
            fill.anchorMin = fill.anchorMax = fill.pivot = new Vector2(0f, 1f);
            fill.anchoredPosition = Vector2.zero;
            fill.sizeDelta = new Vector2(0f, 6f);
            statFill[i] = fill.gameObject.AddComponent<Image>();
            statFill[i].color = new Color(0.8f, 0.84f, 0.88f, 1f);
            statFill[i].raycastTarget = false;
            statValue[i] = Label(stats, "", 13, Bright, TextAlignmentOptions.TopRight, new Vector2(StatBar - 10f, y), new Vector2(112f, 20f), true);
        }
    }

    // The face in a portrait box: the model's portrait filling the box, or the colour square.
    private static void ShowFace(Image face, Sprite picture, Color color, float plainSize)
    {
        Image back = face.transform.parent.GetComponent<Image>();
        float box = ((RectTransform)face.transform.parent).sizeDelta.x;
        if (picture != null)
        {
            if (face.sprite != picture) face.sprite = picture;
            face.color = Color.white;
            face.preserveAspect = true;
            face.rectTransform.sizeDelta = new Vector2(box + 10f, box + 10f);
            if (back != null) back.enabled = false;
        }
        else
        {
            Sprite plain = HudArt.Rounded(8);   // always: a kit icon (Sell, Move...) must not stay on (review)
            if (face.sprite != plain) face.sprite = plain;
            face.color = color;
            face.preserveAspect = false;
            face.rectTransform.sizeDelta = new Vector2(plainSize, plainSize);
            if (back != null) back.enabled = true;
        }
    }

    private void ShowHeader(string name, Color color, int rarity, string note)
    {
        Set(infoName, name);
        ShowFace(portrait, UiKit.Portrait(name.ToLowerInvariant()), color, 28f);
        Color level = TowerView.ColorOfLevel(Mathf.Max(1, rarity));
        for (int i = 0; i < 3; i++)
        {
            bool shown = rarity > 0;
            if (pips[i].gameObject.activeSelf != shown) pips[i].gameObject.SetActive(shown);
            pips[i].sprite = HudArt.Icon(i < rarity ? "dot" : "ring");
            pips[i].color = i < rarity ? level : HudOverlay.Edge;
        }
        string head = rarity > 0 ? "<color=#" + ColorUtility.ToHtmlStringRGB(level) + ">" + TowerView.LevelName(rarity).Substring(0, 1) + TowerView.LevelName(rarity).Substring(1).ToLowerInvariant() + "</color>" : "";
        if (note.Length > 0) head += (head.Length > 0 ? "  \u00b7  " : "") + note;
        Set(infoRarity, head);
        infoRarity.rectTransform.anchoredPosition = new Vector2(rarity > 0 ? 128f : 80f, -41f);
    }

    // Damage a hit, shots a second, range: a bar each against a fixed top, the number beside it.
    // Hidden for what does not shoot (a pylon, a collector, the core).
    private void ShowStats(TowerState t)
    {
        bool shown = t != null && t.PowerCapacity == 0;
        if (statsRoot.activeSelf != shown) statsRoot.SetActive(shown);
        infoText.rectTransform.anchoredPosition = new Vector2(14f, shown ? -156f : -78f);
        infoText.rectTransform.sizeDelta = new Vector2(302f, shown ? 96f : 174f);
        if (!shown) return;
        float rate = 50f / Mathf.Max(1, t.FireIntervalTicks);
        // The first bar is damage a SECOND (2026-10-28, the student: a slow tower should not show a
        // full bar for one big hit); the number beside it gives the hit and the second.
        float dps = t.Damage * t.Targets * rate + t.GearDps;
        float[] share = { dps / 30f, rate / 10f, t.RangeTiles / 9f };
        string[] text = { t.Damage.ToString("0.#") + (t.Targets > 1 ? "\u00d7" + t.Targets : "") + "  \u00b7  " + dps.ToString("0.#") + "/s", rate.ToString("0.#") + "/s", t.RangeTiles.ToString("0.#") };
        for (int i = 0; i < 3; i++)
        {
            statFill[i].rectTransform.sizeDelta = new Vector2(StatBar * Mathf.Clamp01(share[i]), 6f);
            Set(statValue[i], text[i]);
        }
    }

    private static string PathName(TowerState t)
    {
        TowerLevelMod[] list = TowerUpgradeChoices.For(t.Def);
        return TowerUpgradeChoices.IsValidFor(t.Def, t.Upgrade) && list[t.Upgrade].Path > 0 ? list[t.Upgrade].PathName : "";
    }

    // Under the stat bars: what else the tower does, its upgrades, gear, power and target.
    private string Detail(TowerState t)
    {
        var text = new System.Text.StringBuilder();
        var tags = new List<string>();
        if (t.PowerCapacity > 0) tags.Add("powers " + t.PowerCapacity + " towers within " + t.PowerRadius.ToString("0.#"));
        else
        {
            tags.Add(t.Def.DamageType.ToString().ToLowerInvariant());
            if (t.CanHitFlying) tags.Add("hits flyers");
            if (t.SplashSquared > 0f) tags.Add("splash " + (Mathf.Sqrt(t.SplashSquared) / Mathf.Max(0.01f, Host.Map.NodeDiameter)).ToString("0.##"));
            if (t.SlowTicks > 0) tags.Add("slows to " + (t.SlowFactor * 100f).ToString("0") + "%");
            if (t.CritEvery > 0) tags.Add("every " + t.CritEvery + (t.CritEvery == 2 ? "nd" : t.CritEvery == 3 ? "rd" : "th") + " shot \u00d7" + t.CritMul.ToString("0.#"));
            if (t.FlyingDamageMul != 1f) tags.Add("\u00d7" + t.FlyingDamageMul.ToString("0.#") + " to flyers");
            if (t.BurnTicks > 0) tags.Add("burns " + t.BurnDps.ToString("0.#") + "/s");
            if (t.ExposeTicks > 0) tags.Add("+" + ((t.ExposeMul - 1f) * 100f).ToString("0") + "% damage taken");
            if (t.ExecuteBelow > 0f) tags.Add("finishes under " + (t.ExecuteBelow * 100f).ToString("0") + "%");
            if (t.IgnoresResist) tags.Add("ignores armour");
        }
        if (t.Lure) tags.Add("draws enemies");
        if (t.Beacon) tags.Add("+1 ore nearby");
        text.Append("<color=#cbd5e1>").Append(string.Join("  \u00b7  ", tags)).Append("</color>\n");
        if (playerBuilder.UpgradesOn)
        {
            string names = PlayerBuilder.UpgradeNames(t);
            text.Append("<color=#94a3b8>upgrades</color> ").Append(names.Length > 0 ? names : "none yet").Append('\n');
        }
        if (t.PowerCapacity == 0) text.Append("<color=#94a3b8>gear</color> ").Append(GearLine(t)).Append('\n');
        if (playerBuilder.PowerRule && !t.OnBench && !t.Powered) text.Append("<color=#f87171>no power: out of reach, or the sources are full</color>\n");
        if (playerBuilder.TargetingOn && t.PowerCapacity == 0) text.Append("<color=#94a3b8>shoots</color> ").Append(PlayerBuilder.ModeName(t.Mode));
        return text.ToString();
    }

    private string Describe(TowerState t)
    {
        TowerDef d = t.Def;
        string hex = ColorUtility.ToHtmlStringRGB(TowerView.ColorOfLevel(t.Rarity));
        var text = new System.Text.StringBuilder();
        text.Append("<size=24><b>").Append(Title(d.Id)).Append("</b></size>   <color=#").Append(hex).Append("><b>").Append(TowerView.LevelName(t.Rarity)).Append("</b></color>\n");
        if (t.PowerCapacity > 0)
        {
            text.Append("powers up to ").Append(t.PowerCapacity).Append(" towers within ").Append(t.PowerRadius.ToString("0.#")).Append(" tiles (the gold tiles)\nno attack of its own\n");
            if (playerBuilder.UpgradesOn)
            {
                string upgradeNames = PlayerBuilder.UpgradeNames(t);
                text.Append("<color=#94a3b8>upgrades:</color> ").Append(upgradeNames.Length > 0 ? upgradeNames : "none yet").Append('\n');
            }
            return text.ToString();
        }
        float perSecond = t.Damage * t.Targets * 50f / Mathf.Max(1, t.FireIntervalTicks) + t.GearDps;
        text.Append(d.DamageType.ToString().ToLowerInvariant()).Append("  ·  ").Append(t.Damage.ToString("0.#")).Append(" damage every ")
            .Append((t.FireIntervalTicks / 50f).ToString("0.##")).Append(" s  (").Append(perSecond.ToString("0.#")).Append(" a second)\n");
        text.Append("range ").Append(t.RangeTiles.ToString("0.#")).Append(" tiles  ·  ").Append(t.CanHitFlying ? "hits flyers" : "ground only").Append('\n');
        if (t.Targets > 1) text.Append("hits ").Append(t.Targets).Append(" enemies at once\n");
        if (t.SplashSquared > 0f) text.Append("splash ").Append((Mathf.Sqrt(t.SplashSquared) / Mathf.Max(0.01f, Host.Map.NodeDiameter)).ToString("0.##")).Append(" tiles\n");
        if (t.SlowTicks > 0) text.Append("slows to ").Append((t.SlowFactor * 100f).ToString("0")).Append("% for ").Append((t.SlowTicks / 50f).ToString("0.#")).Append(" s\n");
        text.Append("<color=#94a3b8>gear (").Append(t.GearSlots).Append(t.GearSlots == 1 ? " slot" : " slots").Append("):</color> ").Append(GearLine(t)).Append('\n');
        if (playerBuilder.UpgradesOn)
        {
            string names = PlayerBuilder.UpgradeNames(t);
            text.Append("<color=#94a3b8>upgrades:</color> ").Append(names.Length > 0 ? names : "none yet");
            if (playerBuilder.HasUpgradeLeft(t)) text.Append("  (next: ").Append(TowerView.LevelName(t.Rarity + 1).ToLowerInvariant()).Append(", ").Append(playerBuilder.UpgradeCostFor(t).ToString("0.#")).Append(", key U)");
            text.Append('\n');
        }
        if (playerBuilder.PowerRule && !t.OnBench)
            text.Append("<color=#94a3b8>power:</color> ").Append(t.Powered ? "on" : "<color=#f87171>OFF: out of reach of the core or a collector, or they are full</color>").Append('\n');
        if (playerBuilder.TargetingOn) text.Append("<color=#94a3b8>shoots:</color> ").Append(PlayerBuilder.ModeName(t.Mode)).Append("  (key T)").Append('\n');
        if (!Host.Config.FeedDuplicates) return text.ToString();
        if (t.Level < TowerState.MaxLevel)
            text.Append("<color=#94a3b8>next level:</color> ").Append(d.LevelMod(t.Level + 1).Label).Append("\n<color=#94a3b8>merge ").Append(playerBuilder.MergeCount).Append(' ').Append(TowerView.LevelName(t.Level).ToLowerInvariant()).Append(' ').Append(d.Id).Append("s: drag one onto another</color>");
        else text.Append("<color=#94a3b8>top level</color>");
        return text.ToString();
    }

    private string GearLine(TowerState tower)
    {
        string line = "";
        for (int g = 0; g < TowerState.MaxGearSlots; g++)
        {
            if (tower.Gear[g] == TowerState.NoGear) continue;
            if (line.Length > 0) line += ", ";
            line += Host.Sim.GearLibrary[tower.Gear[g]].Id;
        }
        return line.Length > 0 ? line : "no gear";
    }

    private void UpdateDragIcon()
    {
        bool show = Dragging && Mouse.current != null && PointerOverHud();
        if (dragIcon.gameObject.activeSelf != show) dragIcon.gameObject.SetActive(show);
        if (!show) return;

        Color color = Bright;
        if (playerBuilder.Tool == BuildTool.Deploy && playerBuilder.Benched(playerBuilder.SelectedBench) != null) color = TowerView.ColorOfTower(playerBuilder.Benched(playerBuilder.SelectedBench).Def);
        else if (playerBuilder.Tool == BuildTool.EquipGear && playerBuilder.SelectedOverflow >= 0 && playerBuilder.SelectedOverflow < Host.State.GearOverflow.Count) color = TowerView.ColorOfGear(Host.State.GearOverflow[playerBuilder.SelectedOverflow]);
        else if (playerBuilder.Tool == BuildTool.EquipGear && playerBuilder.SelectedInventory >= 0) color = TowerView.ColorOfGear(Host.State.GearInventory[playerBuilder.SelectedInventory]);
        else if (playerBuilder.Tool == BuildTool.Tower && playerBuilder.OfferDef(playerBuilder.SelectedOffer) != null) color = TowerView.ColorOfTower(playerBuilder.OfferDef(playerBuilder.SelectedOffer));
        color.a = 0.85f;
        dragImage.color = color;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, Mouse.current.position.ReadValue(), null, out Vector2 local)) dragIcon.anchoredPosition = local;
    }

    // ------------------------------------------------------------------ small helpers

    // The kit's panel darkened to leather: the inspect pane and the hover card carry many lines
    // of light text with coloured tags written for a dark back, so they keep a dark back in the
    // kit's frame rather than turning to parchment (ruling, 2026-12-11).
    private static void Leather(Image image, Color fallback)
    {
        UiKit.Dress(image, "Panel", fallback);
        if (UiKit.Present) image.color = new Color(0.36f, 0.29f, 0.23f, 0.98f);
    }

    // An outline tinted for state: on the kit's sprites a light tint, never a flat colour.
    private static void Tint(Image outline, Color color)
    {
        if (!UiKit.Present) { outline.color = color; return; }
        outline.color = color == Edge ? Color.white : Color.Lerp(Color.white, color, 0.6f);
    }

    private Action Button(Transform parent, string text, Vector2 at, float buttonWidth, UnityEngine.Events.UnityAction onClick)
    {
        var action = new Action();
        RectTransform root = Rect("Button", parent);
        root.anchorMin = root.anchorMax = new Vector2(0f, 1f);
        root.pivot = new Vector2(0f, 1f);
        root.anchoredPosition = at;
        root.sizeDelta = new Vector2(buttonWidth, 34f);
        action.root = root.gameObject;
        action.outline = root.gameObject.AddComponent<Image>();
        action.outline.color = Teal;
        action.group = root.gameObject.AddComponent<CanvasGroup>();
        bool kit = UiKit.Present;
        RectTransform inner = Rect("Fill", root);
        inner.anchorMin = Vector2.zero;
        inner.anchorMax = Vector2.one;
        inner.offsetMin = new Vector2(2f, 2f);
        inner.offsetMax = new Vector2(-2f, -2f);
        Image fill = inner.gameObject.AddComponent<Image>();
        fill.color = CardColor;
        fill.raycastTarget = false;
        if (kit) { UiKit.Dress(action.outline, parent == buildArea ? "Tab" : "Button_Stone_Normal", Teal); fill.enabled = false; }
        action.label = Label(root, text, 15, kit ? UiKit.Ink : Gold, TextAlignmentOptions.Center, Vector2.zero, new Vector2(buttonWidth, 34f), true);
        action.label.rectTransform.anchorMin = Vector2.zero;
        action.label.rectTransform.anchorMax = Vector2.one;
        action.label.rectTransform.offsetMin = action.label.rectTransform.offsetMax = Vector2.zero;
        Button button = root.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        button.onClick.AddListener(onClick);
        return action;
    }

    private static void Enable(Action action, bool on)
    {
        action.group.alpha = on ? 1f : 0.4f;
        if (UiKit.Present)
        {
            Sprite s = UiKit.Sprite(on ? "Button_Stone_Normal" : "Button_Stone_Disabled");
            if (action.outline.sprite != s) action.outline.sprite = s;
        }
        else action.outline.color = on ? Teal : Edge;
    }

    private static string Title(string id)
    {
        return string.IsNullOrEmpty(id) ? "" : char.ToUpperInvariant(id[0]) + id.Substring(1);
    }

    private static void Set(TextMeshProUGUI label, string text)
    {
        if (label.text != text) label.text = text;
    }

    private static RectTransform Rect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    private static TextMeshProUGUI Label(Transform parent, string text, float size, Color color, TextAlignmentOptions align, Vector2 at, Vector2 box, bool bold)
    {
        RectTransform rect = Rect("Text", parent);
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = at;
        rect.sizeDelta = box;

        var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
        label.text = text;
        label.fontSize = size;
        label.color = color;
        label.alignment = align;
        label.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        UiKit.UseFont(label, bold && size >= 20f);   // the kit's fonts: Cinzel for headings and big numbers
        label.textWrappingMode = TextWrappingModes.NoWrap;
        // A text too long for its box shrinks to fit, and past that is cut with dots; it never runs over its neighbour.
        label.enableAutoSizing = true;
        label.fontSizeMax = size;
        label.fontSizeMin = Mathf.Max(10f, size * 0.6f);
        label.overflowMode = TextOverflowModes.Ellipsis;
        label.raycastTarget = false;
        return label;
    }
}
