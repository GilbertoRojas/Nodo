using UnityEngine;

// Sprites de un píxel blanco, para dibujar barras, muros y rieles sin necesidad de imágenes.
// También da el material sin luz que usan todos los sprites del juego.
public static class SpriteFactory
{
    static Sprite whiteLeft;
    static Sprite whiteCentered;
    static Material unlit;
    static bool unlitSearched;

    // Un píxel blanco con el pivote a la izquierda. Al escalar en X crece hacia la derecha.
    public static Sprite WhiteLeft()
    {
        if (whiteLeft == null) whiteLeft = Make(new Vector2(0f, 0.5f));
        return whiteLeft;
    }

    // Un píxel blanco con el pivote al centro. Sirve para muros y rieles.
    public static Sprite WhiteCentered()
    {
        if (whiteCentered == null) whiteCentered = Make(new Vector2(0.5f, 0.5f));
        return whiteCentered;
    }

    static Sprite Make(Vector2 pivot)
    {
        var t = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        t.SetPixel(0, 0, Color.white);
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, 1, 1), pivot, 1f);
    }

    // El material Sprite-Unlit-Default de URP 2D. Con él los sprites no dependen de las luces 2D.
    public static Material Unlit()
    {
        if (!unlitSearched)
        {
            unlitSearched = true;
            Shader s = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (s != null) unlit = new Material(s);
        }
        return unlit;
    }

    // Crea un hijo con un SpriteRenderer listo para usar.
    public static SpriteRenderer Add(Transform parent, string name, Sprite sprite, int order, Color color)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var sr = go.AddComponent<SpriteRenderer>();
        Setup(sr, sprite, order, color);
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
}
