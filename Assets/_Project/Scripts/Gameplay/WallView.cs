using UnityEngine;
using Nodo.Core;

// Un muro: un rectángulo oscuro con borde que Sil y los ecos no pueden atravesar.
public class WallView : MonoBehaviour
{
    SpriteRenderer fill;
    SpriteRenderer border;

    public static WallView Create(Transform parent, WallDef w)
    {
        var go = new GameObject("Muro");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(w.X, w.Y, 0f);
        var v = go.AddComponent<WallView>();
        v.border = SpriteFactory.Add(go.transform, "Borde", SpriteFactory.WhiteCentered(), -51, new Color(0.29f, 0.32f, 0.38f, 1f));
        v.border.transform.localScale = new Vector3(w.W + 0.08f, w.H + 0.08f, 1f);
        v.fill = SpriteFactory.Add(go.transform, "Relleno", SpriteFactory.WhiteCentered(), -50, new Color(0.10f, 0.11f, 0.14f, 1f));
        v.fill.transform.localScale = new Vector3(w.W, w.H, 1f);
        return v;
    }

    // En A ciegas los muros se aclaran, porque sin el campo se perderían contra el fondo.
    public void SetBright(bool on)
    {
        border.color = on ? new Color(0.62f, 0.66f, 0.72f, 1f) : new Color(0.29f, 0.32f, 0.38f, 1f);
        fill.color = on ? new Color(0.20f, 0.22f, 0.27f, 1f) : new Color(0.10f, 0.11f, 0.14f, 1f);
    }
}
