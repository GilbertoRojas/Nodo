using UnityEngine;
using Nodo.Core;

// La salida del nivel. Brilla cuando hay silencio encima y se apaga cuando hay ruido.
public class ExitView : MonoBehaviour
{
    SpriteRenderer sr;
    SpriteRenderer halo;
    float t;
    public bool Open;

    public static ExitView Create(Transform parent, float x, float y)
    {
        var go = new GameObject("Salida");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(x, y, 0f);
        var v = go.AddComponent<ExitView>();
        v.halo = SpriteFactory.Add(go.transform, "Halo", Res.Sprite("spr_particula"), 2, new Color(0.98f, 0.78f, 0.46f, 0.3f));
        v.halo.transform.localScale = Vector3.one * 4f;
        v.sr = SpriteFactory.Add(go.transform, "Marco", Res.Sprite("spr_salida"), 2, Color.white);
        return v;
    }

    void Update()
    {
        t += Time.deltaTime;
        // abierta: brilla y gira despacio. Cerrada (con ruido encima): apagada.
        float a = Open ? 1f : 0.35f;
        sr.color = new Color(1f, 1f, 1f, a);
        sr.transform.localRotation = Quaternion.Euler(0f, 0f, Open ? t * 25f : 0f);
        float s = Open ? 1f + Mathf.Sin(t * 4f) * 0.08f : 1f;
        sr.transform.localScale = Vector3.one * s;
        halo.color = new Color(0.98f, 0.78f, 0.46f, Open ? 0.25f + Mathf.Sin(t * 4f) * 0.08f : 0.06f);
    }
}
