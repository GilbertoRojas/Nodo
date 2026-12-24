using UnityEngine;
using Nodo.Core;

// Cómo se ve Sil: cuerpo, antena y mirada del Taller, con toda su animación.
// Se estira al correr, se inclina, parpadea, mira a donde va y su antena vibra con el ruido.
public class SilView : MonoBehaviour
{
    SpriteRenderer glow, shadow, antenna, body, shine, eyes;
    Transform rig;            // lo que se estira y se inclina
    LineRenderer barBack, bar;
    Color c1, c2;
    float size;
    int trail;
    float t, blink = 2f, trailLeft;
    Vector2 squash = Vector2.one, squashVel;
    Vector2 lookAt;
    float lean, hurt;
    bool visible = true;
    const float CenterOffset = 0.10f; // el cuerpo está un poco abajo del centro del dibujo

    public Color BodyColor { get { return c1; } }

    public static SilView Create(Transform parent, float size, int order)
    {
        var go = new GameObject("Vista de Sil");
        go.transform.SetParent(parent, false);
        var v = go.AddComponent<SilView>();
        v.size = size;
        v.Build(order);
        v.Dress(SaveSystem.Data);
        return v;
    }

    void Build(int order)
    {
        glow = SpriteFactory.Add(transform, "Brillo", Res.World("Piezas/particula", size * 2.1f), order - 2, Color.white);
        shadow = SpriteFactory.Add(transform, "Sombra", Res.World("Piezas/particula", size * 0.72f), order - 1, new Color(0f, 0.02f, 0.05f, 0.55f));
        shadow.transform.localPosition = new Vector3(0f, -size * 0.27f, 0f);
        shadow.transform.localScale = new Vector3(1f, 0.34f, 1f);
        rig = new GameObject("Cuerpo").transform;
        rig.SetParent(transform, false);
        antenna = SpriteFactory.Add(rig, "Antena", null, order, Color.white);
        body = SpriteFactory.Add(rig, "Base", null, order + 1, Color.white);
        shine = SpriteFactory.Add(rig, "Luz", null, order + 2, new Color(1f, 1f, 1f, 0.9f));
        eyes = SpriteFactory.Add(rig, "Mirada", null, order + 4, Color.white);
        Vector3 up = new Vector3(0f, size * CenterOffset, 0f);
        antenna.transform.localPosition = body.transform.localPosition = shine.transform.localPosition = eyes.transform.localPosition = up;
        barBack = SpriteFactory.Line(transform, "Aguante fondo", order + 5, new Color(0f, 0.02f, 0.05f, 0.65f), size * 0.085f, 33);
        bar = SpriteFactory.Line(transform, "Aguante", order + 6, Color.white, size * 0.055f, 33);
        barBack.enabled = bar.enabled = false;
    }

    public void Dress(SaveData d) { Dress(d.worn[Catalog.Body], d.worn[Catalog.Antenna], d.worn[Catalog.Eyes], d.worn[Catalog.Trail], d.bodyColor, d.antennaColor); }

    public void Dress(int b, int a, int e, int tr, int colorBody, int colorAntenna)
    {
        string bf = Catalog.Items[Catalog.Body][b].File, af = Catalog.Items[Catalog.Antenna][a].File, ef = Catalog.Items[Catalog.Eyes][e].File;
        c1 = UIKit.Hex(Catalog.BodyColors[colorBody]);
        c2 = UIKit.Hex(Catalog.AntennaColors[colorAntenna]);
        body.sprite = Res.World("Sil/cuerpo_" + bf, size);
        shine.sprite = Res.World("Sil/cuerpo_" + bf + "_luz", size);
        antenna.sprite = Res.World("Sil/antena_" + af, size);
        eyes.sprite = Res.World("Sil/mirada_" + ef, size);
        antenna.color = c2;
        body.color = c1;
        // los audífonos van por delante del cuerpo
        antenna.sortingOrder = body.sortingOrder + (af == "audifonos" ? 2 : -1);
        trail = tr;
    }

    public void SetVisible(bool on)
    {
        visible = on;
        glow.enabled = shadow.enabled = antenna.enabled = body.enabled = shine.enabled = eyes.enabled = on;
        if (!on) barBack.enabled = bar.enabled = false;
    }

    // Un brinquito: al nacer, al recoger algo, al ganar.
    public void Pop(float power = 0.35f) { squash = new Vector2(1f - power, 1f + power); }

    // velocity en unidades por segundo, noise de 0 a 1 (qué tan fuerte suena encima), endurance de 0 a 1.
    public void Tick(Vector2 velocity, float noise, float endurance, float dt, bool leaveTrail = true)
    {
        t += dt;
        float speed = velocity.magnitude;
        bool loud = noise > 0.45f;
        hurt = Mathf.MoveTowards(hurt, loud ? 1f : 0f, dt * 6f);

        // resorte para estirarse y aplastarse
        Vector2 want = Vector2.one;
        float k = Mathf.Clamp01(speed / 3.2f) * 0.13f;
        if (speed > 0.1f) { float v = Mathf.Abs(velocity.y) / speed; want = new Vector2(1f + k * (1f - 2f * v), 1f - k * (1f - 2f * v)); }
        else want.y += Mathf.Sin(t * 2.6f) * 0.025f;
        if (loud) want += new Vector2(Mathf.Sin(t * 47f), Mathf.Cos(t * 53f)) * 0.05f;
        squashVel += (want - squash) * (220f * dt);
        squashVel *= Mathf.Exp(-14f * dt);
        squash += squashVel * dt;
        rig.localScale = new Vector3(squash.x, squash.y, 1f);
        lean = Mathf.Lerp(lean, Mathf.Clamp(-velocity.x * 4.2f, -14f, 14f), 1f - Mathf.Exp(-dt * 10f));
        rig.localRotation = Quaternion.Euler(0f, 0f, lean);
        rig.localPosition = new Vector3(loud ? Mathf.Sin(t * 61f) * 0.015f * size : 0f, Mathf.Abs(Mathf.Sin(t * 9f)) * Mathf.Clamp01(speed / 3f) * 0.045f * size, 0f);

        // la antena vibra con el ruido
        float shake = Mathf.Lerp(1.2f, 9f, Mathf.Clamp01(noise)) * (noise > 0.25f ? 1f : 0.25f);
        antenna.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 58f) * shake * 0.45f + Mathf.Sin(t * 2.1f) * 1.5f);

        // mira a donde camina y parpadea
        Vector2 dir = speed > 0.2f ? velocity / speed : new Vector2(Mathf.Sin(t * 0.7f) * 0.5f, 0f);
        lookAt = Vector2.Lerp(lookAt, dir, 1f - Mathf.Exp(-dt * 8f));
        blink -= dt;
        if (blink < -0.13f) blink = Random.Range(1.6f, 4.5f);
        float open = blink < 0f ? 0.12f : (loud ? 1.14f : 1f);
        eyes.transform.localPosition = new Vector3(lookAt.x * 0.045f * size, size * CenterOffset + lookAt.y * 0.03f * size, 0f);
        // el parpadeo se cierra a la altura de los ojos, que están abajo del centro del dibujo
        float eyeY = -0.113f * size;
        eyes.transform.localScale = new Vector3(1f, open, 1f);
        eyes.transform.localPosition += new Vector3(0f, eyeY * (1f - open), 0f);

        Color noiseTint = new Color(1f, 0.42f, 0.30f);
        body.color = Color.Lerp(c1, noiseTint, Mathf.Clamp01(endurance * 0.75f + hurt * 0.12f));
        glow.color = Color.Lerp(new Color(c1.r, c1.g, c1.b, 0.34f), new Color(1f, 0.45f, 0.25f, 0.55f), Mathf.Max(endurance, hurt * 0.4f));

        // la estela sale según lo que avanza
        if (leaveTrail && visible && Fx.I != null && speed > 0.5f)
        {
            trailLeft -= speed * dt;
            if (trailLeft <= 0f) { trailLeft = trail == 2 ? 0.55f : 0.32f; Fx.I.Trail(trail, (Vector2)transform.position - velocity.normalized * 0.15f - Vector2.up * size * 0.12f, Color.Lerp(c2, Color.white, 0.25f)); }
        }
        Gauge(endurance);
    }

    // El aguante es un aro que se cierra alrededor de Sil.
    void Gauge(float v)
    {
        bool show = visible && v > 0.015f;
        if (barBack.enabled != show) barBack.enabled = bar.enabled = show;
        if (!show) return;
        Arc(barBack, 1f);
        Arc(bar, Mathf.Clamp01(v));
        Color c = Color.Lerp(new Color(1f, 0.82f, 0.36f), new Color(1f, 0.26f, 0.20f), v);
        if (v > 0.7f) c = Color.Lerp(c, Color.white, 0.5f + 0.5f * Mathf.Sin(t * 26f));
        bar.startColor = bar.endColor = c;
    }

    void Arc(LineRenderer l, float amount)
    {
        float r = size * 0.53f;
        int n = l.positionCount;
        for (int i = 0; i < n; i++)
        {
            float a = Mathf.PI * 0.5f - amount * Mathf.PI * 2f * i / (n - 1);
            l.SetPosition(i, new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r + size * 0.02f, 0f));
        }
    }
}
