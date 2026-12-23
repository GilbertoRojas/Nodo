using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// Ayudantes para armar la interfaz por código con uGUI y texto Legacy.
// Todo se mide con una resolución de referencia de 1920 x 1080.
public static class UIKit
{
    public static readonly Color Bone = Hex("F1EFE8");
    public static readonly Color Teal = Hex("5DCAA5");
    public static readonly Color DarkTeal = Hex("285C50");
    public static readonly Color Orange = Hex("D85A30");
    public static readonly Color Blue = Hex("378ADD");
    public static readonly Color Yellow = Hex("FAC775");
    public static readonly Color Bg = Hex("111318");
    public static readonly Color Panel = Hex("1B1F26");
    public static readonly Color Muted = new Color(0.62f, 0.64f, 0.68f, 1f);

    static Font font;

    public static Font Font
    {
        get
        {
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return font;
        }
    }

    public static Color Hex(string h)
    {
        Color c;
        ColorUtility.TryParseHtmlString("#" + h, out c);
        return c;
    }

    public static RectTransform Node(Transform parent, string name)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = 5; // UI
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

    // Fondo de color que tapa todo el padre y bloquea los toques de abajo.
    public static Image Backdrop(Transform parent, Color color)
    {
        Image img = Image(parent, "Fondo", null, color);
        Stretch(img.rectTransform);
        img.raycastTarget = true;
        return img;
    }

    public static Image PanelBox(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        Image img = Image(parent, name, null, Panel);
        Place(img.rectTransform, anchor, pos, size);
        img.raycastTarget = true;
        var outline = img.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(1f, 1f, 1f, 0.08f);
        outline.effectDistance = new Vector2(2f, -2f);
        return img;
    }

    public static Text Label(Transform parent, string text, int size, Color color, TextAnchor align)
    {
        RectTransform rt = Node(parent, "Texto");
        var t = rt.gameObject.AddComponent<Text>();
        t.font = Font;
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        t.lineSpacing = 1.05f;
        return t;
    }

    public static Text Label(Transform parent, string text, int size, Color color, TextAnchor align,
                             Vector2 anchor, Vector2 pos, Vector2 boxSize)
    {
        Text t = Label(parent, text, size, color, align);
        Place(t.rectTransform, anchor, pos, boxSize);
        return t;
    }

    static ColorBlock Tints(Color normal, Color hover)
    {
        ColorBlock cb = ColorBlock.defaultColorBlock;
        cb.normalColor = normal;
        cb.highlightedColor = hover;
        cb.pressedColor = Teal;
        cb.selectedColor = normal;
        cb.disabledColor = new Color(0.4f, 0.4f, 0.42f, 1f);
        cb.fadeDuration = 0.08f;
        return cb;
    }

    // Botón de puro texto, color hueso, amarillo al pasar el ratón.
    public static Button TextButton(Transform parent, string text, int size, Action onClick,
                                    Vector2 anchor, Vector2 pos, Vector2 boxSize)
    {
        Text t = Label(parent, text, size, Color.white, TextAnchor.MiddleCenter, anchor, pos, boxSize);
        t.gameObject.name = "Boton " + text;
        t.raycastTarget = true;
        var b = t.gameObject.AddComponent<Button>();
        b.targetGraphic = t;
        b.colors = Tints(Bone, Yellow);
        Navigation n = b.navigation;
        n.mode = Navigation.Mode.None;
        b.navigation = n;
        if (onClick != null) b.onClick.AddListener(new UnityAction(onClick));
        return b;
    }

    // Botón con fondo, para paneles.
    public static Button BoxButton(Transform parent, string text, int size, Action onClick,
                                   Vector2 anchor, Vector2 pos, Vector2 boxSize)
    {
        Image bg = Image(parent, "Boton " + text, null, Color.white);
        Place(bg.rectTransform, anchor, pos, boxSize);
        bg.raycastTarget = true;
        var b = bg.gameObject.AddComponent<Button>();
        b.targetGraphic = bg;
        ColorBlock cb = Tints(new Color(0.17f, 0.19f, 0.24f, 1f), new Color(0.24f, 0.27f, 0.33f, 1f));
        cb.pressedColor = DarkTeal;
        b.colors = cb;
        Navigation n = b.navigation;
        n.mode = Navigation.Mode.None;
        b.navigation = n;
        Text t = Label(bg.transform, text, size, Bone, TextAnchor.MiddleCenter);
        Stretch(t.rectTransform);
        if (onClick != null) b.onClick.AddListener(new UnityAction(onClick));
        return b;
    }

    // Botón con ícono y, si se da, una etiqueta abajo.
    public static Button IconButton(Transform parent, Sprite icon, string label, int labelSize, Action onClick,
                                    Vector2 anchor, Vector2 pos, float iconSize)
    {
        RectTransform root = Node(parent, "Boton " + (label ?? icon.name));
        float h = iconSize + (string.IsNullOrEmpty(label) ? 0f : labelSize * 2.4f);
        Place(root, anchor, pos, new Vector2(Mathf.Max(iconSize, labelSize * 9f), h));
        Image img = Image(root, "Icono", icon, Color.white);
        Place(img.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -iconSize * 0.5f), new Vector2(iconSize, iconSize));
        img.raycastTarget = true;
        var b = root.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        b.colors = Tints(Color.white, Yellow);
        Navigation n = b.navigation;
        n.mode = Navigation.Mode.None;
        b.navigation = n;
        if (!string.IsNullOrEmpty(label))
        {
            Text t = Label(root, label, labelSize, Bone, TextAnchor.UpperCenter);
            t.rectTransform.anchorMin = new Vector2(0f, 0f);
            t.rectTransform.anchorMax = new Vector2(1f, 0f);
            t.rectTransform.pivot = new Vector2(0.5f, 0f);
            t.rectTransform.anchoredPosition = Vector2.zero;
            t.rectTransform.sizeDelta = new Vector2(0f, labelSize * 2.4f);
        }
        if (onClick != null) b.onClick.AddListener(new UnityAction(onClick));
        return b;
    }

    public static CanvasGroup Group(GameObject go)
    {
        var g = go.GetComponent<CanvasGroup>();
        if (g == null) g = go.AddComponent<CanvasGroup>();
        return g;
    }

    public static string Seconds(float s)
    {
        return s.ToString("0.0") + " s";
    }
}
