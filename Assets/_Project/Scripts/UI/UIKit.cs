using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Ayudantes para armar la interfaz por código con uGUI. Todo se mide con una pantalla de referencia de 1920 x 1080.
public static class UIKit
{
    public static readonly Color Ink = Hex("0B0F1C"), Panel = Hex("18203A"), PanelLight = Hex("2A3658"), Line = Hex("3D4B75");
    public static readonly Color Bone = Hex("F6F1E6"), Muted = Hex("A3B0CC");
    public static readonly Color Mint = Hex("7CF0C8"), MintDeep = Hex("1FA583"), Coral = Hex("FF6B4A"), Amber = Hex("FFC857"), Violet = Hex("A884FF"), Sky = Hex("6FB8FF"), Pink = Hex("FF8FB1");

    static Font title, body, strong;
    public static Font TitleFont { get { if (title == null) title = Res.Font("Fredoka-Bold") ?? Fallback; return title; } }
    public static Font StrongFont { get { if (strong == null) strong = Res.Font("Fredoka-SemiBold") ?? Fallback; return strong; } }
    public static Font BodyFont { get { if (body == null) body = Res.Font("Poppins-Medium") ?? Fallback; return body; } }
    static Font Fallback { get { return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } }

    public static Color Hex(string h) { Color c; ColorUtility.TryParseHtmlString("#" + h, out c); return c; }
    public static Color Alpha(Color c, float a) { return new Color(c.r, c.g, c.b, a); }
    public static Color Darker(Color c, float k) { return new Color(c.r * k, c.g * k, c.b * k, c.a); }

    // ===================== Lo básico =====================

    public static RectTransform Node(Transform parent, string name)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = 5;
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    // Ocupa todo el padre.
    public static RectTransform Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        return rt;
    }

    // Coloca con un anclaje (0 a 1 en cada eje), posición relativa al anclaje y tamaño.
    public static RectTransform Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    public static readonly Vector2 Center = new Vector2(0.5f, 0.5f), Top = new Vector2(0.5f, 1f), Bottom = new Vector2(0.5f, 0f),
        Left = new Vector2(0f, 0.5f), Right = new Vector2(1f, 0.5f), TopLeft = new Vector2(0f, 1f), TopRight = new Vector2(1f, 1f),
        BottomLeft = new Vector2(0f, 0f), BottomRight = new Vector2(1f, 0f);

    public static Image Image(Transform parent, string name, Sprite sprite, Color color)
    {
        RectTransform rt = Node(parent, name);
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = false;
        img.preserveAspect = sprite != null;
        return img;
    }

    public static Image Icon(Transform parent, string icon, Color color, Vector2 anchor, Vector2 pos, float size)
    {
        Image i = Image(parent, icon, Res.Sprite("UI/" + icon), color);
        Place(i.rectTransform, anchor, pos, new Vector2(size, size));
        return i;
    }

    // Una caja de esquinas redondas. sprite: caja_panel, caja_boton, caja_plana, caja_linea.
    public static Image Box(Transform parent, string name, string sprite, float border, Color color, float radius = 1f)
    {
        Image img = Image(parent, name, Res.Sliced("UI/" + sprite, border), color);
        img.type = UnityEngine.UI.Image.Type.Sliced;
        img.preserveAspect = false;
        img.pixelsPerUnitMultiplier = 1f / Mathf.Max(0.05f, radius);
        return img;
    }

    // Fondo de color que tapa todo el padre y bloquea los toques de abajo.
    public static Image Backdrop(Transform parent, Color color)
    {
        Image img = Image(parent, "Fondo", null, color);
        Stretch(img.rectTransform);
        // se sale un poco de la pantalla para que la zona segura no deje franjas
        img.rectTransform.offsetMin = new Vector2(-400f, -400f);
        img.rectTransform.offsetMax = new Vector2(400f, 400f);
        img.raycastTarget = true;
        return img;
    }

    // Panel con sombra y orilla de luz.
    public static Image PanelBox(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        RectTransform root = Place(Node(parent, name), anchor, pos, size);
        Image sh = Box(root, "Sombra", "caja_sombra", 70f, new Color(0f, 0f, 0f, 0.55f));
        Stretch(sh.rectTransform);
        sh.rectTransform.offsetMin = new Vector2(-38f, -54f);
        sh.rectTransform.offsetMax = new Vector2(38f, 24f);
        Image img = Box(root, "Panel", "caja_panel", 52f, Panel);
        Stretch(img.rectTransform);
        img.raycastTarget = true;
        Image ln = Box(img.transform, "Orilla", "caja_linea", 48f, Alpha(Line, 0.9f), 1.05f);
        Stretch(ln.rectTransform);
        return img;
    }

    // ===================== Textos =====================

    public static Text Label(Transform parent, string text, int size, Color color, TextAnchor align)
    {
        RectTransform rt = Node(parent, "Texto");
        var t = rt.gameObject.AddComponent<Text>();
        t.font = BodyFont;
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        t.lineSpacing = 0.92f; // Poppins trae mucho aire entre renglones
        return t;
    }

    public static Text Label(Transform parent, string text, int size, Color color, TextAnchor align, Vector2 anchor, Vector2 pos, Vector2 boxSize)
    {
        Text t = Label(parent, text, size, color, align);
        Place(t.rectTransform, anchor, pos, boxSize);
        return t;
    }

    public static Text Title(Transform parent, string text, int size, Color color, TextAnchor align, Vector2 anchor, Vector2 pos, Vector2 boxSize)
    {
        Text t = Label(parent, text, size, color, align, anchor, pos, boxSize);
        t.font = TitleFont;
        t.lineSpacing = 1f;
        return t;
    }

    public static Text Strong(Transform parent, string text, int size, Color color, TextAnchor align, Vector2 anchor, Vector2 pos, Vector2 boxSize)
    {
        Text t = Label(parent, text, size, color, align, anchor, pos, boxSize);
        t.font = StrongFont;
        t.lineSpacing = 1f;
        return t;
    }

    // Que el texto se encoja si no cabe.
    public static Text Fit(Text t, int min) { t.resizeTextForBestFit = true; t.resizeTextMinSize = min; t.resizeTextMaxSize = t.fontSize; t.verticalOverflow = VerticalWrapMode.Truncate; return t; }

    public static Text Shade(Text t, float a = 0.75f)
    {
        var s = t.gameObject.AddComponent<Shadow>();
        s.effectColor = new Color(0f, 0.01f, 0.04f, a);
        s.effectDistance = new Vector2(0f, -3f);
        return t;
    }

    // ===================== Botones =====================

    static Button MakeButton(GameObject go, Graphic target, Action onClick, bool back)
    {
        var b = go.AddComponent<Button>();
        b.targetGraphic = target;
        b.transition = Selectable.Transition.None;
        Navigation n = b.navigation;
        n.mode = Navigation.Mode.None;
        b.navigation = n;
        go.AddComponent<UiPress>();
        b.onClick.AddListener(() => { if (Sfx.I != null) { if (back) Sfx.I.Back(); else Sfx.I.Button(); } });
        if (onClick != null) b.onClick.AddListener(() => onClick());
        return b;
    }

    // Botón gordo, con canto de abajo como tecla.
    public static Button BigButton(Transform parent, string text, int size, Color color, Action onClick, Vector2 anchor, Vector2 pos, Vector2 box, string icon = null)
    {
        Image bg = Box(parent, "Boton " + text, "caja_boton", 50f, color);
        Place(bg.rectTransform, anchor, pos, box);
        bg.raycastTarget = true;
        Color ink = color.grayscale > 0.5f ? Ink : Bone;
        float shift = icon != null ? box.y * 0.36f : 0f;
        Text t = Label(bg.transform, text, size, ink, TextAnchor.MiddleCenter);
        t.font = TitleFont;
        Stretch(t.rectTransform);
        t.rectTransform.offsetMin = new Vector2(18f + shift, 12f);
        t.rectTransform.offsetMax = new Vector2(-18f, 0f);
        Fit(t, 14);
        if (icon != null)
        {
            float s = box.y * 0.52f;
            // el ícono va pegado al texto, no a la orilla
            float w = Mathf.Min(t.preferredWidth, box.x - shift - 36f);
            Icon(bg.transform, icon, ink, Center, new Vector2(shift * 0.5f - w * 0.5f - s * 0.62f, 6f), s);
        }
        return MakeButton(bg.gameObject, bg, onClick, false);
    }

    // Botón de puro texto.
    public static Button TextButton(Transform parent, string text, int size, Color color, Action onClick, Vector2 anchor, Vector2 pos, Vector2 box)
    {
        Text t = Label(parent, text, size, color, TextAnchor.MiddleCenter, anchor, pos, box);
        t.font = StrongFont;
        t.gameObject.name = "Boton " + text;
        t.raycastTarget = true;
        return MakeButton(t.gameObject, t, onClick, false);
    }

    // Botón redondo con ícono.
    public static Button RoundButton(Transform parent, string icon, Color bg, Color fg, Action onClick, Vector2 anchor, Vector2 pos, float size, bool back = false)
    {
        Image c = Image(parent, "Boton " + icon, Res.Sprite("UI/circulo"), bg);
        Place(c.rectTransform, anchor, pos, new Vector2(size, size));
        c.raycastTarget = true;
        Icon(c.transform, icon, fg, Center, Vector2.zero, size * 0.62f);
        return MakeButton(c.gameObject, c, onClick, back);
    }

    // El de regresar, siempre en la misma esquina.
    public static Button BackButton(Transform parent, Action onClick)
    {
        return RoundButton(parent, "ic_izq", PanelLight, Bone, onClick, TopLeft, new Vector2(78f, -72f), 92f, true);
    }

    // Una tarjeta que se puede tocar.
    public static Button CardButton(Transform parent, string name, Color color, Action onClick, Vector2 anchor, Vector2 pos, Vector2 box)
    {
        Image bg = Box(parent, name, "caja_panel", 52f, color);
        Place(bg.rectTransform, anchor, pos, box);
        bg.raycastTarget = true;
        return MakeButton(bg.gameObject, bg, onClick, false);
    }

    public static void Enable(Button b, bool on) { b.interactable = on; Group(b.gameObject).alpha = on ? 1f : 0.45f; }

    // ===================== Controles =====================

    public static Slider Slider(Transform parent, float value, Action<float> onChange, Vector2 anchor, Vector2 pos, float width)
    {
        RectTransform root = Place(Node(parent, "Deslizador"), anchor, pos, new Vector2(width, 60f));
        Image hit = root.gameObject.AddComponent<Image>(); // para que toda la franja reciba el dedo
        hit.color = Color.clear;
        Image track = Box(root, "Riel", "caja_plana", 40f, Ink, 0.4f);
        track.rectTransform.anchorMin = new Vector2(0f, 0.5f); track.rectTransform.anchorMax = new Vector2(1f, 0.5f);
        track.rectTransform.sizeDelta = new Vector2(0f, 22f); track.rectTransform.anchoredPosition = Vector2.zero;
        RectTransform area = Stretch(Node(root, "Area"));
        area.offsetMin = new Vector2(4f, 0f); area.offsetMax = new Vector2(-4f, 0f);
        Image fill = Box(area, "Relleno", "caja_plana", 40f, Mint, 0.36f);
        fill.rectTransform.sizeDelta = new Vector2(0f, -46f); // el Slider estira la altura, esto la deja en 14
        RectTransform harea = Stretch(Node(root, "Manija area"));
        harea.offsetMin = new Vector2(20f, 0f); harea.offsetMax = new Vector2(-20f, 0f);
        Image knob = Image(harea, "Perilla", Res.Sprite("UI/circulo"), Bone);
        knob.rectTransform.sizeDelta = new Vector2(52f, -8f);
        var s = root.gameObject.AddComponent<Slider>();
        s.fillRect = fill.rectTransform;
        s.handleRect = knob.rectTransform;
        s.targetGraphic = knob;
        s.transition = Selectable.Transition.None;
        s.minValue = 0f; s.maxValue = 1f;
        s.value = value;
        Navigation n = s.navigation; n.mode = Navigation.Mode.None; s.navigation = n;
        s.onValueChanged.AddListener(v => onChange(v));
        return s;
    }

    // Un interruptor con su nombre a la izquierda.
    public static void Toggle(Transform parent, string icon, string text, bool value, Action<bool> onChange, Vector2 anchor, Vector2 pos, float width)
    {
        Button row = CardButton(parent, "Opcion " + text, PanelLight, null, anchor, pos, new Vector2(width, 88f));
        Icon(row.transform, icon, Mint, Left, new Vector2(52f, 0f), 48f);
        Text t = Label(row.transform, text, 28, Bone, TextAnchor.MiddleLeft, Left, new Vector2(94f + (width - 240f) * 0.5f, 0f), new Vector2(width - 240f, 80f));
        Fit(t, 16);
        Image pill = Box(row.transform, "Pastilla", "caja_plana", 40f, Ink, 0.62f);
        Place(pill.rectTransform, Right, new Vector2(-76f, 0f), new Vector2(104f, 50f));
        Image knob = Image(pill.transform, "Perilla", Res.Sprite("UI/circulo"), Bone);
        Place(knob.rectTransform, Center, Vector2.zero, new Vector2(40f, 40f));
        bool on = value;
        Action<float> draw = k => { knob.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(-27f, 27f, k), 0f); pill.color = Color.Lerp(Ink, MintDeep, k); };
        draw(on ? 1f : 0f);
        row.onClick.AddListener(() => { on = !on; float a = on ? 0f : 1f; UiTween.Run(pill.gameObject, 0.16f, k => draw(Mathf.Lerp(a, 1f - a, k))); onChange(on); });
    }

    // La moneda del Taller: una chispa y el número.
    public static Text SparkChip(Transform parent, Vector2 anchor, Vector2 pos, Action onClick = null)
    {
        Image bg = Box(parent, "Chispas", "caja_plana", 40f, Alpha(Ink, 0.82f), 0.8f);
        Place(bg.rectTransform, anchor, pos, new Vector2(190f, 68f));
        Image s = Image(bg.transform, "Chispa", Res.Sprite("Piezas/chispa"), Hex("FFE08A"));
        Place(s.rectTransform, Left, new Vector2(40f, 0f), new Vector2(62f, 62f));
        Text t = Strong(bg.transform, SaveSystem.Data.sparks.ToString(), 38, Bone, TextAnchor.MiddleCenter, Center, new Vector2(24f, 0f), new Vector2(120f, 60f));
        if (onClick != null) { bg.raycastTarget = true; MakeButton(bg.gameObject, bg, onClick, false); }
        return t;
    }

    public static CanvasGroup Group(GameObject go)
    {
        var g = go.GetComponent<CanvasGroup>();
        return g != null ? g : go.AddComponent<CanvasGroup>();
    }

    // Entra con un brinquito y apareciendo.
    public static void Enter(RectTransform rt, float delay = 0f, float from = 0.86f)
    {
        CanvasGroup g = Group(rt.gameObject);
        Vector3 s = rt.localScale;
        UiTween.Run(rt.gameObject, 0.30f, k => { g.alpha = Mathf.Clamp01(k * 2f); rt.localScale = s * Mathf.LerpUnclamped(from, 1f, UiTween.Back(k)); }, null, delay);
    }

    // Entra deslizándose.
    public static void Slide(RectTransform rt, Vector2 from, float delay = 0f, float time = 0.34f)
    {
        CanvasGroup g = Group(rt.gameObject);
        Vector2 p = rt.anchoredPosition;
        UiTween.Run(rt.gameObject, time, k => { float e = 1f - (1f - k) * (1f - k) * (1f - k); g.alpha = Mathf.Clamp01(k * 1.6f); rt.anchoredPosition = p + from * (1f - e); }, null, delay);
    }

    public static string Seconds(float s)
    {
        if (s >= 60f) return Mathf.FloorToInt(s / 60f) + ":" + Mathf.FloorToInt(s % 60f).ToString("00");
        return s.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " s";
    }
}

// Los botones se hunden al tocarlos.
public class UiPress : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerEnterHandler, IPointerExitHandler
{
    float s = 1f, target = 1f, baseScale = -1f;
    bool down, over;
    Button button;

    void Awake() { button = GetComponent<Button>(); }
    bool Active { get { return button == null || button.interactable; } }
    public void OnPointerDown(PointerEventData e) { down = true; }
    public void OnPointerUp(PointerEventData e) { down = false; }
    public void OnPointerEnter(PointerEventData e) { over = !Application.isMobilePlatform; }
    public void OnPointerExit(PointerEventData e) { over = false; down = false; }

    void Update()
    {
        target = !Active ? 1f : down ? 0.93f : over ? 1.04f : 1f;
        if (Mathf.Abs(s - target) < 0.0005f && baseScale > 0f) return;
        if (baseScale < 0f) { if (transform.localScale.x < 0.99f) return; baseScale = 1f; } // espera a que termine de entrar
        s = Mathf.Lerp(s, target, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 26f));
        transform.localScale = Vector3.one * s;
    }
}
