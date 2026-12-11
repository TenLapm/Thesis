using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// The pause menu (2026-12-11, Docs/superpowers/specs/2026-12-11-pause-menu-design.md): Resume,
// Settings (empty for now, the student: "it can be blank for now") and Main menu, which asks first
// and is hidden in a study session that is not practice, so a participant cannot end one by
// accident (the experimenter has Ctrl+Shift+Q, StudySessionView).
//
// Esc opens it when the builder has nothing to cancel; the menu button by the resource plank
// (HudOverlay) opens it too. While it is open time is frozen (Time.timeScale 0; the simulation is
// fed scaled time, so nothing ticks and nothing is recorded) and the value before is given back on
// closing. This is not the wave's pause (GameSpeedController), which refuses to pause a build phase
// and is shown on its own button. View only: no game rule here.
//
// It runs before PlayerBuilder so it reads Esc before the builder cancels its hand or selection.
[DefaultExecutionOrder(-50)]
public class PauseMenu : MonoBehaviour
{
    public static bool IsOpen { get; private set; }
    private static PauseMenu instance;

    private GameObject root, menuPage, settingsPage, confirmPage, mainMenuButton;
    private PlayerBuilder builder;
    private SimHost host;
    private float timeBefore = 1f;

    // Entering play mode without a domain reload keeps statics: a menu left open must not carry over.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Forget() { IsOpen = false; instance = null; }

    public static void Open() { if (instance != null) instance.Show(); }

    void Awake() { instance = this; }

    void OnDestroy()
    {
        // Leaving the scene with the menu open must not leave the next scene frozen.
        if (instance == this) { instance = null; if (IsOpen) { IsOpen = false; Time.timeScale = 1f; } }
    }

    void Start()
    {
        builder = FindFirstObjectByType<PlayerBuilder>();
        host = SimHost.Find();
        Build();
        root.SetActive(false);
    }

    void Update()
    {
        Keyboard k = Keyboard.current;
        if (k == null || !k.escapeKey.wasPressedThisFrame) return;
        if (IsOpen)
        {
            if (menuPage.activeSelf) Hide(); else ShowPage(menuPage);   // Esc on a sub-page: back
        }
        else if (builder == null || !builder.HasSomethingToCancel) Show();
    }

    private void Show()
    {
        if (IsOpen) return;
        IsOpen = true;
        timeBefore = Time.timeScale;
        Time.timeScale = 0f;
        // A real study session hides Main menu (see the top of the file).
        bool study = host != null && host.Study != null && !host.Study.Practice;
        mainMenuButton.SetActive(!study);
        ((RectTransform)menuPage.transform).sizeDelta = new Vector2(420f, study ? 274f : 344f);   // no empty row
        root.SetActive(true);
        ShowPage(menuPage);
    }

    private void Hide()
    {
        if (!IsOpen) return;
        IsOpen = false;
        root.SetActive(false);
        Time.timeScale = timeBefore;
    }

    private void ShowPage(GameObject page)
    {
        menuPage.SetActive(page == menuPage);
        settingsPage.SetActive(page == settingsPage);
        confirmPage.SetActive(page == confirmPage);
    }

    private void EndSession()
    {
        IsOpen = false;
        Time.timeScale = 1f;
        SessionSetup.ReturnToStart();   // the replay and the telemetry are saved as the scene closes
    }

    private void Build()
    {
        root = new GameObject("Pause menu", typeof(RectTransform));
        root.transform.SetParent(transform, false);
        UiKit.Stretch((RectTransform)root.transform);
        // Its own canvas above the whole HUD, whatever order the HUD's pieces were made in.
        Canvas canvas = root.AddComponent<Canvas>();
        canvas.overrideSorting = true;
        canvas.sortingOrder = 100;
        root.AddComponent<GraphicRaycaster>();

        // The dimmer takes every click, so nothing behind the menu can be pressed.
        var dim = new GameObject("Dim", typeof(RectTransform));
        dim.transform.SetParent(root.transform, false);
        UiKit.Stretch((RectTransform)dim.transform);
        dim.AddComponent<Image>().color = new Color(0.05f, 0.04f, 0.03f, 0.6f);

        menuPage = Page("Menu", "PAUSED", 344f);
        Item(menuPage, "Resume", "Gold", 0, Hide);
        Item(menuPage, "Settings", "Stone", 1, () => ShowPage(settingsPage));
        mainMenuButton = Item(menuPage, "Main menu", "Stone", 2, () => ShowPage(confirmPage));

        settingsPage = Page("Settings", "SETTINGS", 274f);
        Note(settingsPage, "No settings yet.");
        Item(settingsPage, "Back", "Stone", 1, () => ShowPage(menuPage));

        confirmPage = Page("Confirm", "MAIN MENU", 314f);
        Note(confirmPage, "End this session and go to the start screen?");
        Item(confirmPage, "Stay", "Stone", 1, () => ShowPage(menuPage));
        Item(confirmPage, "End session", "Stone", 2, EndSession);
    }

    // A card in the middle of the screen with a title; its content is placed by row.
    private GameObject Page(string name, string title, float height)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(root.transform, false);
        var r = (RectTransform)go.transform;
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0.5f);
        r.sizeDelta = new Vector2(420f, height);
        UiKit.Frame(go.transform, "Panel", new Color(0.36f, 0.29f, 0.23f, 0.97f));
        TextMeshProUGUI label = UiKit.Label(go.transform, title, 30f, true);
        label.color = UiKit.Ink;   // the card is parchment: dark ink, as on the wave scroll
        label.alignment = TextAlignmentOptions.Center;
        // Cinzel's line is taller than its size: with the kit's ellipsis a short box drops the line whole.
        label.overflowMode = TextOverflowModes.Overflow;
        Top(label.rectTransform, 24f, 52f, 360f);
        return go;
    }

    private static GameObject Item(GameObject page, string text, string kind, int row, System.Action onClick)
    {
        Button b = UiKit.Button(page.transform, kind, text, onClick);
        Top((RectTransform)b.transform, 92f + row * 70f, 56f, 280f);
        return b.gameObject;
    }

    private static void Note(GameObject page, string text)
    {
        TextMeshProUGUI label = UiKit.Label(page.transform, text, 19f, false);
        label.color = UiKit.Ink;
        label.fontStyle = TMPro.FontStyles.Bold;   // the body face's regular reads faint on parchment
        label.alignment = TextAlignmentOptions.Center;
        label.textWrappingMode = TextWrappingModes.Normal;
        Top(label.rectTransform, 90f, 56f, 360f);
    }

    // Centred horizontally, `top` units below the page's top edge.
    private static void Top(RectTransform r, float top, float height, float width)
    {
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 1f);
        r.anchoredPosition = new Vector2(0f, -top);
        r.sizeDelta = new Vector2(width, height);
    }
}
