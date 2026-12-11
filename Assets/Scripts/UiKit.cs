using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// The interface kit at run time (2026-12-11; Docs/superpowers/specs/2026-12-11-daylight-ground-ui-design.md
// §5): the sprites Tools/blender/ui/render_ui.py renders into Resources/UI (wood, parchment, stone
// and gold, nine-sliced by UiSpriteImport), and helpers that make the HUD's pieces from them.
//
// Every helper falls back to what the HUD drew before (HudArt's rounded panels and code-drawn
// icons) when a sprite is missing, so a scene or a build without the kit still has a working HUD.
// View only: a button calls the action it is given and nothing else.
public static class UiKit
{
    private static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();

    // The colours the kit's text is written in: dark ink on parchment, cream on wood and stone.
    public static readonly Color Ink = new Color(0.23f, 0.16f, 0.1f);
    public static readonly Color Cream = new Color(0.98f, 0.94f, 0.84f);
    public static readonly Color GoldText = new Color(1f, 0.85f, 0.35f);

    // The sprite Resources/UI/<name>, or null; looked up once.
    public static Sprite Sprite(string name)
    {
        if (!sprites.TryGetValue(name, out Sprite s))
        {
            s = Resources.Load<Sprite>("UI/" + name);
            sprites[name] = s;
        }
        return s;
    }

    public static bool Present => Sprite("Panel") != null;

    // A sliced Image of the frame `name` filling `parent`'s rect (stretch it as you need), or a
    // rounded panel tinted `fallback` without the kit.
    public static Image Frame(Transform parent, string name, Color fallback)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        Stretch((RectTransform)go.transform);
        Image image = go.AddComponent<Image>();
        Dress(image, name, fallback);
        return image;
    }

    // Puts the frame `name` on an Image that exists: the kit's sprite in white, or the rounded
    // panel in `fallback`.
    public static void Dress(Image image, string name, Color fallback)
    {
        Sprite s = Sprite(name);
        image.sprite = s != null ? s : HudArt.Rounded(8);
        image.type = Image.Type.Sliced;
        image.pixelsPerUnitMultiplier = s != null ? 2f : 1f;   // the kit is rendered at twice its size
        image.color = s != null ? Color.white : fallback;
    }

    // A stone or gold button with its four looks, a label, and a small lift on hover and sink on
    // press (UiPress). `kind` is "Stone" or "Gold".
    public static Button Button(Transform parent, string kind, string label, System.Action onClick)
    {
        var go = new GameObject("Button " + label, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        Image image = go.AddComponent<Image>();
        Dress(image, "Button_" + kind + "_Normal", kind == "Gold" ? new Color(0.85f, 0.66f, 0.2f) : new Color(0.5f, 0.48f, 0.45f));
        Button button = go.AddComponent<Button>();
        button.targetGraphic = image;
        if (Sprite("Button_" + kind + "_Normal") != null)
        {
            button.transition = Selectable.Transition.SpriteSwap;
            button.spriteState = new SpriteState
            {
                highlightedSprite = Sprite("Button_" + kind + "_Hover"),
                selectedSprite = Sprite("Button_" + kind + "_Normal"),
                pressedSprite = Sprite("Button_" + kind + "_Pressed"),
                disabledSprite = Sprite("Button_" + kind + "_Disabled"),
            };
        }
        if (onClick != null) button.onClick.AddListener(() => onClick());
        TextMeshProUGUI text = Label(go.transform, label, 18f, true);
        text.color = Ink;   // dark ink reads on both the light stone and the gold
        text.alignment = TextAlignmentOptions.Center;
        Stretch(text.rectTransform);
        go.AddComponent<UiPress>().Content = text.rectTransform;
        return button;
    }

    // A line of text. Titles in the kit's title font (Cinzel), the rest in its body font (Nunito);
    // TextMeshPro's default font while those are not in the project.
    public static TextMeshProUGUI Label(Transform parent, string text, float size, bool title)
    {
        var go = new GameObject("Label", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var label = go.AddComponent<TextMeshProUGUI>();
        UseFont(label, title);
        label.text = text;
        label.fontSize = size;
        label.fontStyle = title ? FontStyles.Bold : FontStyles.Normal;
        label.color = Cream;
        label.raycastTarget = false;
        label.enableWordWrapping = false;
        label.overflowMode = TextOverflowModes.Ellipsis;
        return label;
    }

    // An icon `size` pixels square: the kit's Icon_<name>, else the nearest of HudArt's.
    public static Image Icon(Transform parent, string name, float size)
    {
        var go = new GameObject("Icon " + name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        ((RectTransform)go.transform).sizeDelta = new Vector2(size, size);
        Image image = go.AddComponent<Image>();
        image.raycastTarget = false;
        image.preserveAspect = true;
        Sprite s = Sprite("Icon_" + name);
        image.sprite = s != null ? s : HudArt.Icon(OldIcon(name));
        image.color = s != null ? Color.white : Cream;
        return image;
    }

    // A tower's or a board piece's picture for the build bar: Portrait_<id>, or null.
    public static Sprite Portrait(string id) { return Sprite("Portrait_" + id); }

    public static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    private static string OldIcon(string name)
    {
        switch (name)
        {
            case "Ore": return "gem";
            case "Power": return "bolt";
            case "Heart": return "heart";
            case "Pause": return "pause";
            case "Speed1": case "Speed3": case "Speed6": return "play";
            case "Target": return "target";
            case "Upgrade": return "up";
            case "Move": return "move";
            case "Repair": return "wrench";
            case "Research1": case "Research2": case "Research3": return "flask";
            default: return "ring";
        }
    }

    // The kit's fonts, made from the TTFs in Resources/UI/Fonts when they are there (SIL OFL). Dynamic, so no atlas is baked by hand.
    private static TMP_FontAsset title, body;
    private static bool fontsLooked;

    // Sets the kit's title (Cinzel) or text (Nunito) font on a label, if the fonts are in the
    // project; every HUD label helper calls it, so the whole HUD shares two faces.
    public static void UseFont(TextMeshProUGUI label, bool title)
    {
        TMP_FontAsset font = title ? TitleFont() : BodyFont();
        if (font != null) label.font = font;
    }

    private static TMP_FontAsset TitleFont() { LookForFonts(); return title; }
    private static TMP_FontAsset BodyFont() { LookForFonts(); return body; }

    private static void LookForFonts()
    {
        if (fontsLooked) return;
        fontsLooked = true;
        // Google Fonts' variable files (downloaded 2026-12-11 with the student's yes; each beside its
        // OFL text). Unity reads their regular weight; titles and labels are drawn bold by TMP.
        Font cinzel = Resources.Load<Font>("UI/Fonts/Cinzel");
        Font nunito = Resources.Load<Font>("UI/Fonts/Nunito");
        if (cinzel != null) title = TMP_FontAsset.CreateFontAsset(cinzel);
        if (nunito != null) body = TMP_FontAsset.CreateFontAsset(nunito);
    }
}

// A button's content lifts two pixels on hover and sinks one on press, over a tenth of a second:
// the feel of a block on the table, not a flat colour swap. View only.
public class UiPress : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    public RectTransform Content;
    private float target, now;
    private bool over, down;

    public void OnPointerEnter(PointerEventData e) { over = true; Aim(); }
    public void OnPointerExit(PointerEventData e) { over = false; down = false; Aim(); }
    public void OnPointerDown(PointerEventData e) { down = true; Aim(); }
    public void OnPointerUp(PointerEventData e) { down = false; Aim(); }

    private void Aim() { target = down ? -1f : over ? 2f : 0f; }

    void Update()
    {
        if (Content == null || Mathf.Approximately(now, target)) return;
        now = Mathf.MoveTowards(now, target, Time.unscaledDeltaTime * 30f);   // 3 px in 0.1 s
        Content.anchoredPosition = new Vector2(0f, now);
    }
}
