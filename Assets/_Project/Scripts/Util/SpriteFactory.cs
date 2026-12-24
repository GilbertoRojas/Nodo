using UnityEngine;

// Ayudantes para poner sprites en el mundo y el material sin luz que usan todos.
public static class SpriteFactory
{
    static Sprite whiteLeft, whiteCentered;
    static Material unlit;
    static bool unlitSearched;

    // Un pixel blanco con el pivote a la izquierda: al escalar en X crece hacia la derecha.
    public static Sprite WhiteLeft() { if (whiteLeft == null) whiteLeft = Make(new Vector2(0f, 0.5f)); return whiteLeft; }

    // Un pixel blanco con el pivote al centro. Sirve para rieles y líneas.
    public static Sprite WhiteCentered() { if (whiteCentered == null) whiteCentered = Make(new Vector2(0.5f, 0.5f)); return whiteCentered; }

    static Sprite Make(Vector2 pivot)
    {
        var t = new Texture2D(4, 4, TextureFormat.RGBA32, false);
        var c = new Color32[16];
        for (int i = 0; i < 16; i++) c[i] = new Color32(255, 255, 255, 255);
        t.SetPixels32(c);
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, 4, 4), pivot, 4f, 0, SpriteMeshType.FullRect);
    }

    // El material Sprite-Unlit-Default de URP 2D. Con él los sprites no dependen de las luces 2D.
    public static Material Unlit()
    {
        if (!unlitSearched)
        {
            unlitSearched = true;
            Shader s = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (s == null) s = Shader.Find("Sprites/Default");
            if (s != null) unlit = new Material(s);
        }
        return unlit;
    }

    public static SpriteRenderer Add(Transform parent, string name, Sprite sprite, int order, Color color)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var sr = go.AddComponent<SpriteRenderer>();
        Setup(sr, sprite, order, color);
        return sr;
    }

    // Una placa que se estira sin deformar las esquinas. size va en unidades del mundo.
    public static SpriteRenderer AddSliced(Transform parent, string name, Sprite sprite, int order, Color color, Vector2 size)
    {
        SpriteRenderer sr = Add(parent, name, sprite, order, color);
        sr.drawMode = SpriteDrawMode.Sliced;
        sr.size = size;
        return sr;
    }

    public static void Setup(SpriteRenderer sr, Sprite sprite, int order, Color color)
    {
        sr.sprite = sprite;
        sr.sortingOrder = order;
        sr.color = color;
        Material m = Unlit();
        if (m != null) sr.sharedMaterial = m;
    }

    // Una línea con puntas redondas.
    public static LineRenderer Line(Transform parent, string name, int order, Color color, float width, int points, bool loop = false)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var l = go.AddComponent<LineRenderer>();
        l.sharedMaterial = Unlit();
        l.useWorldSpace = false;
        l.sortingOrder = order;
        l.startColor = l.endColor = color;
        l.startWidth = l.endWidth = width;
        l.numCapVertices = 4;
        l.numCornerVertices = 3;
        l.loop = loop;
        l.positionCount = points;
        l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return l;
    }
}
