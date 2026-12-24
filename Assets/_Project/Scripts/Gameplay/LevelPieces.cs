using System.Collections.Generic;
using UnityEngine;
using Nodo.Core;

// Las piezas que se ven en un nivel además de Sil, los ecos y las bocinas.
// Cada una es chiquita: guarda sus dibujos y se anima en Tick.

// Un muro: placas de metal del color de la zona, con sombra. Los muros grandes llevan rejillas y manómetros.
public static class WallView
{
    public static void Create(Transform parent, WallDef w, Color tint, bool mirror)
    {
        var go = new GameObject(mirror ? "Espejo" : "Muro");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(w.X, w.Y, 0f);
        Transform t = go.transform;
        SpriteFactory.AddSliced(t, "Sombra", Res.Sliced("UI/caja_plana", 40f, 160f), -50, new Color(0f, 0.01f, 0.03f, 0.45f), new Vector2(w.W + 0.22f, w.H + 0.22f)).transform.localPosition = new Vector3(0.07f, -0.10f, 0f);
        // se parte en placas a lo largo, cada una con un tono apenas distinto
        bool wide = w.W >= w.H;
        float len = Mathf.Max(w.W, w.H), thick = Mathf.Min(w.W, w.H);
        int n = mirror ? 1 : Mathf.Max(1, Mathf.RoundToInt(len / Mathf.Max(1.5f, thick * 1.25f)));
        float ppu = Mathf.Clamp(150f / Mathf.Max(0.3f, thick), 110f, 330f); // en muros delgados la orilla se hace más fina
        Sprite s = Res.Sliced(mirror ? "Piezas/espejo" : "Piezas/muro", 36f, ppu);
        float part = len / n;
        for (int i = 0; i < n; i++)
        {
            float at = (i + 0.5f) * part - len * 0.5f;
            int seed = Mathf.Abs(Mathf.RoundToInt((w.X * 13.7f + w.Y * 7.3f) * 10f) + i * 37);
            Color c = mirror ? new Color(0.78f, 0.93f, 1f) : tint * (0.90f + (seed % 5) * 0.035f);
            c.a = 1f;
            Vector3 pos = wide ? new Vector3(at, 0f, 0f) : new Vector3(0f, at, 0f);
            Vector2 size = wide ? new Vector2(part + 0.04f, w.H + 0.05f) : new Vector2(w.W + 0.05f, part + 0.04f);
            SpriteFactory.AddSliced(t, "Placa", s, -40, c, size).transform.localPosition = pos;
            if (mirror || thick < 1.2f) continue;
            float d = Mathf.Min(size.x, size.y) * 0.62f;
            if (seed % 3 == 0)
            {
                SpriteFactory.Add(t, "Manometro", Res.World("Piezas/manometro", 0.98f), -39, Color.white).transform.localPosition = pos;
                SpriteRenderer a = SpriteFactory.Add(t, "Aguja", Res.World("Piezas/aguja", 0.98f), -38, Color.white);
                a.transform.localPosition = pos;
                a.gameObject.AddComponent<GaugeNeedle>().Offset = seed;
            }
            else SpriteFactory.Add(t, "Rejilla", Res.World("Piezas/rejilla", d), -39, Color.white).transform.localPosition = pos;
        }
    }
}

// La aguja de los manómetros de adorno: tiembla con el ruido de la máquina.
public class GaugeNeedle : MonoBehaviour
{
    public float Offset;
    void Update()
    {
        float t = Time.time + Offset;
        transform.localRotation = Quaternion.Euler(0f, 0f, -58f + Mathf.Sin(t * 1.3f) * 16f + Mathf.Sin(t * 23f) * 5f);
    }
}

// La salida. Un portal que se abre cuando hay silencio encima; cuatro hojas lo tapan si hay ruido.
public class ExitView : MonoBehaviour
{
    SpriteRenderer glow, spiral, rim;
    readonly Transform[] leaves = new Transform[4];
    readonly List<SpriteRenderer> pips = new List<SpriteRenderer>();
    float open, t;
    Color color;
    const float Size = 1.5f;
    float beacon;

    public bool Open { get; set; }

    public static ExitView Create(Transform parent, float x, float y, int sparks, Color color)
    {
        var go = new GameObject("Salida");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(x, y, 0f);
        var e = go.AddComponent<ExitView>();
        e.color = color;
        e.glow = SpriteFactory.Add(go.transform, "Brillo", Res.World("Piezas/particula", Size * 2.6f), 10, Color.white);
        e.spiral = SpriteFactory.Add(go.transform, "Espiral", Res.World("Piezas/salida_espiral", Size), 11, Color.white);
        for (int i = 0; i < 4; i++)
        {
            SpriteRenderer s = SpriteFactory.Add(go.transform, "Hoja", Res.World("Piezas/salida_hoja", Size), 12, new Color(0.55f, 0.60f, 0.72f));
            s.transform.localRotation = Quaternion.Euler(0f, 0f, i * 90f);
            e.leaves[i] = s.transform;
        }
        e.rim = SpriteFactory.Add(go.transform, "Aro", Res.World("Piezas/salida_aro", Size), 13, Color.white);
        for (int i = 0; i < sparks; i++)
        {
            SpriteRenderer p = SpriteFactory.Add(go.transform, "Chispa", Res.World("Piezas/chispa", 0.4f), 14, Color.white);
            float a = (90f + (i - (sparks - 1) * 0.5f) * 40f) * Mathf.Deg2Rad;
            p.transform.localPosition = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * 0.92f;
            e.pips.Add(p);
        }
        e.SetSparks(0);
        return e;
    }

    public void SetSparks(int got) { for (int i = 0; i < pips.Count; i++) pips[i].color = i < got ? new Color(1f, 0.88f, 0.5f) : new Color(0.12f, 0.14f, 0.2f, 0.85f); }

    public void Tick(float dt)
    {
        t += dt;
        open = Mathf.MoveTowards(open, Open ? 1f : 0f, dt * 4f);
        float k = open * open * (3f - 2f * open);
        for (int i = 0; i < 4; i++)
        {
            // las hojas giran y se meten detrás del aro
            leaves[i].localRotation = Quaternion.Euler(0f, 0f, i * 90f + k * 75f);
            leaves[i].localScale = Vector3.one * Mathf.Lerp(1f, 0.02f, k);
            Vector3 dir = Quaternion.Euler(0f, 0f, i * 90f + 45f + k * 75f) * Vector3.right;
            leaves[i].localPosition = dir * (k * 0.42f);
        }
        spiral.transform.localRotation = Quaternion.Euler(0f, 0f, -t * 110f);
        spiral.color = new Color(color.r, color.g, color.b, 0.15f + 0.85f * k);
        rim.color = Color.Lerp(new Color(0.60f, 0.64f, 0.75f), Color.Lerp(color, Color.white, 0.15f), k);
        rim.transform.localRotation = Quaternion.Euler(0f, 0f, t * 12f);
        float b = 1f + Mathf.Sin(t * 3.4f) * 0.03f * k;
        transform.localScale = Vector3.one * b;
        glow.color = new Color(color.r, color.g, color.b, 0.12f + 0.50f * k + 0.10f * Mathf.Sin(t * 3.4f) * k);
        // un anillo de vez en cuando, para que siempre se sepa a dónde hay que llegar
        beacon -= dt;
        if (beacon <= 0f && Fx.I != null) { beacon = 1.9f; Fx.I.Ring(transform.position, new Color(color.r, color.g, color.b, Open ? 0.75f : 0.35f), Size * 0.5f, Size * 1.05f, 1.1f, 9); }
    }
}

// Una chispa de silencio.
public class SparkView : MonoBehaviour
{
    SpriteRenderer glow, star;
    float t;
    public bool Taken { get; private set; }
    public SparkDef Def { get; private set; }

    public static SparkView Create(Transform parent, SparkDef d, int i)
    {
        var go = new GameObject("Chispa");
        go.transform.SetParent(parent, false);
        var s = go.AddComponent<SparkView>();
        s.Def = d;
        s.t = i * 1.3f;
        s.glow = SpriteFactory.Add(go.transform, "Brillo", Res.World("Piezas/particula", 1.9f), 15, new Color(1f, 0.85f, 0.45f, 0.5f));
        s.star = SpriteFactory.Add(go.transform, "Estrella", Res.World("Piezas/chispa", 0.86f), 16, new Color(1f, 0.90f, 0.56f));
        s.ResetState();
        return s;
    }

    public void ResetState() { Taken = false; gameObject.SetActive(true); transform.localPosition = new Vector3(Def.X, Def.Y, 0f); }
    public void Take() { Taken = true; gameObject.SetActive(false); }

    public void Tick(float dt)
    {
        t += dt;
        transform.localPosition = new Vector3(Def.X, Def.Y + Mathf.Sin(t * 2.2f) * 0.07f, 0f);
        star.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 1.3f) * 14f);
        star.transform.localScale = Vector3.one * (1f + Mathf.Sin(t * 5f) * 0.06f);
        glow.color = new Color(1f, 0.85f, 0.45f, 0.42f + 0.16f * Mathf.Sin(t * 5f));
    }
}

// Una compuerta con su oído. La puerta se abre mientras el oído está en silencio.
public class GateView : MonoBehaviour
{
    SpriteRenderer top, bottom, ear, earGlow;
    LineRenderer wire;
    float open, t;
    public GateDef Def { get; private set; }
    public bool Blocks { get { return open < 0.7f; } }
    public bool Quiet { get; private set; }

    public static GateView Create(Transform parent, GateDef d)
    {
        var go = new GameObject("Compuerta");
        go.transform.SetParent(parent, false);
        var g = go.AddComponent<GateView>();
        g.Def = d;
        Sprite s = Res.Sliced("Piezas/puerta", 40f, 230f);
        g.top = SpriteFactory.AddSliced(go.transform, "Hoja de arriba", s, -44, UIKit.Amber, Vector2.one);
        g.bottom = SpriteFactory.AddSliced(go.transform, "Hoja de abajo", s, -44, UIKit.Amber, Vector2.one);
        g.earGlow = SpriteFactory.Add(go.transform, "Brillo del oído", Res.World("Piezas/particula", 2.1f), 9, Color.white);
        g.ear = SpriteFactory.Add(go.transform, "Oído", Res.World("Piezas/oido", 0.92f), 10, Color.white);
        g.ear.transform.localPosition = g.earGlow.transform.localPosition = new Vector3(d.SX, d.SY, 0f);
        // el cable que une al oído con su puerta
        g.wire = SpriteFactory.Line(go.transform, "Cable", -60, Color.white, 0.07f, 24);
        Vector2 a = new Vector2(d.SX, d.SY), b = new Vector2(d.Door.X, d.Door.Y + d.Door.H * 0.5f * Mathf.Sign(d.SY - d.Door.Y));
        for (int i = 0; i < 24; i++)
        {
            float k = i / 23f;
            Vector2 p = Vector2.Lerp(a, b, k);
            p.y -= Mathf.Sin(k * Mathf.PI) * 0.55f;
            g.wire.SetPosition(i, p);
        }
        return g;
    }

    public void ResetState(bool quiet) { Quiet = quiet; open = quiet ? 1f : 0f; Draw(); }

    public void Tick(bool quiet, float dt)
    {
        if (quiet != Quiet && Sfx.I != null) Sfx.I.Play(quiet ? "compuerta_abre" : "compuerta_cierra", 0.7f);
        Quiet = quiet;
        open = Mathf.MoveTowards(open, quiet ? 1f : 0f, dt / (quiet ? 0.35f : 0.6f)); // los mismos tiempos que usa el solver
        t += dt;
        Draw();
    }

    void Draw()
    {
        float h = Def.Door.H * 0.5f, k = Mathf.Lerp(1f, 0.10f, open * open * (3f - 2f * open));
        top.size = bottom.size = new Vector2(Def.Door.W, h * k);
        top.transform.localPosition = new Vector3(Def.Door.X, Def.Door.Y + Def.Door.H * 0.5f - h * k * 0.5f, 0f);
        bottom.transform.localPosition = new Vector3(Def.Door.X, Def.Door.Y - Def.Door.H * 0.5f + h * k * 0.5f, 0f);
        Color c = Color.Lerp(UIKit.Coral, UIKit.Mint, open);
        ear.color = c;
        ear.transform.localScale = Vector3.one * (1f + Mathf.Sin(t * (Quiet ? 3f : 21f)) * 0.035f);
        earGlow.color = new Color(c.r, c.g, c.b, 0.45f);
        wire.startColor = wire.endColor = new Color(c.r, c.g, c.b, 0.75f);
    }
}

// El centinela: hace su ronda entre dos puntos sin importarle el ruido.
public class SentinelView : MonoBehaviour
{
    const float Size = 1.25f;
    SentinelDef def;
    SpriteRenderer glow, body, face, danger;
    float t;
    public Vector2 Position { get { return transform.position; } }

    public static SentinelView Create(Transform parent, SentinelDef d)
    {
        // su ronda se ve como una línea de puntos
        Vector2 a = new Vector2(d.AX, d.AY), b = new Vector2(d.BX, d.BY);
        int n = Mathf.Max(2, Mathf.RoundToInt((b - a).magnitude / 0.42f));
        for (int i = 0; i <= n; i++)
        {
            SpriteRenderer p = SpriteFactory.Add(parent, "Ronda", Res.World("Piezas/bocina_tapa", 0.55f), 16, new Color(0.80f, 0.55f, 1f, 0.55f));
            p.transform.localPosition = Vector2.Lerp(a, b, i / (float)n);
        }
        var go = new GameObject("Centinela");
        go.transform.SetParent(parent, false);
        var s = go.AddComponent<SentinelView>();
        s.def = d;
        s.danger = SpriteFactory.Add(go.transform, "Peligro", Res.World("Piezas/onda", SentinelDef.KillRadius * 2.35f), 17, new Color(1f, 0.45f, 0.6f, 0.6f));
        s.glow = SpriteFactory.Add(go.transform, "Brillo", Res.World("Piezas/particula", Size * 2.2f), 17, new Color(0.72f, 0.35f, 1f, 0.5f));
        s.body = SpriteFactory.Add(go.transform, "Cuerpo", Res.World("Ecos/centinela", Size), 22, new Color(0.69f, 0.42f, 1f));
        s.face = SpriteFactory.Add(go.transform, "Cara", Res.World("Ecos/cara_centinela", Size), 23, Color.white);
        s.Tick(0.0, 0f);
        return s;
    }

    public void Tick(double clock, float dt)
    {
        float x, y;
        def.At(clock, out x, out y);
        Vector2 old = transform.localPosition;
        transform.localPosition = new Vector3(x, y, 0f);
        t += dt;
        Vector2 v = dt > 0f ? ((Vector2)transform.localPosition - old) / dt : Vector2.zero;
        body.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Clamp(-v.x * 5f, -18f, 18f) + Mathf.Sin(t * 2f) * 3f);
        face.transform.localPosition = Vector2.ClampMagnitude(v * 0.03f, 0.08f);
        danger.transform.localScale = Vector3.one * (1f + Mathf.Sin(t * 6f) * 0.05f);
        glow.color = new Color(0.72f, 0.35f, 1f, 0.42f + 0.16f * Mathf.Sin(t * 6f));
    }
}

// El motor del nivel 8 y el núcleo del 16. Calm va de 0 (rugiendo) a 1 (callado).
public class MotorView : MonoBehaviour
{
    SpriteRenderer glow, basePlate, blades, ring, heart, heartCore;
    bool core;
    float calm, spin, t, size, wake = 1f;
    public float Calm { get; set; }
    public bool Awake { get; set; }

    public static MotorView Create(Transform parent, Vector2 pos, bool core, float size)
    {
        var go = new GameObject(core ? "Núcleo" : "Motor");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        var m = go.AddComponent<MotorView>();
        m.core = core;
        m.size = size;
        m.Awake = true;
        m.glow = SpriteFactory.Add(go.transform, "Brillo", Res.World("Piezas/particula", size * 2.4f), -30, Color.white);
        m.basePlate = SpriteFactory.Add(go.transform, "Base", Res.World(core ? "Piezas/nucleo_petalos" : "Piezas/motor_base", size), -29, Color.white);
        m.blades = SpriteFactory.Add(go.transform, "Aspas", Res.World(core ? "Piezas/nucleo_anillo" : "Piezas/motor_aspas", size * (core ? 0.94f : 1f)), -28, Color.white);
        if (core) m.ring = SpriteFactory.Add(go.transform, "Aro", Res.World("Piezas/nucleo_anillo", size * 1.32f), -28, Color.white);
        m.heart = SpriteFactory.Add(go.transform, "Corazón", Res.World("Piezas/corazon", size * 1.1f), -27, Color.white);
        m.heartCore = SpriteFactory.Add(go.transform, "Luz", Res.World("Piezas/corazon", size * 0.5f), -26, Color.white);
        return m;
    }

    public void Tick(double clock, int harmonic, float dt)
    {
        t += dt;
        calm = Mathf.Lerp(calm, Calm, 1f - Mathf.Exp(-dt * 5f));
        wake = Mathf.MoveTowards(wake, Awake ? 1f : 0f, dt * 1.2f);
        float rage = (1f - calm) * wake;
        spin += dt * Mathf.Lerp(12f, 210f, rage);
        blades.transform.localRotation = Quaternion.Euler(0f, 0f, -spin);
        if (ring != null) { ring.transform.localRotation = Quaternion.Euler(0f, 0f, spin * 0.45f); ring.color = Color.Lerp(new Color(0.30f, 0.36f, 0.48f, 0.7f), new Color(1f, 0.76f, 0.36f, 0.95f), rage); }
        basePlate.transform.localRotation = Quaternion.Euler(0f, 0f, core ? Mathf.Sin(t * 0.8f) * 6f : spin * 0.05f);
        float beat = Mathf.Max(0f, Mathf.Cos((float)((clock * 0.35 * harmonic) % 1.0) * Mathf.PI * 2f));
        transform.localScale = Vector3.one * (1f + beat * 0.05f * rage);
        Vector2 jitter = new Vector2(Mathf.Sin(t * 63f), Mathf.Cos(t * 71f)) * 0.025f * rage;
        basePlate.transform.localPosition = blades.transform.localPosition = jitter;
        basePlate.color = Color.Lerp(new Color(0.26f, 0.32f, 0.42f), core ? new Color(0.58f, 0.32f, 0.78f) : new Color(0.55f, 0.59f, 0.68f), wake * Mathf.Lerp(0.45f, 1f, rage));
        blades.color = Color.Lerp(new Color(0.36f, 0.44f, 0.55f), core ? new Color(1f, 0.55f, 0.36f) : new Color(0.85f, 0.38f, 0.26f), rage);
        Color hot = core ? new Color(1f, 0.28f, 0.42f) : new Color(1f, 0.52f, 0.26f), cold = new Color(0.45f, 0.95f, 0.78f);
        Color c = Color.Lerp(cold, hot, rage);
        heart.color = new Color(c.r, c.g, c.b, (0.55f + 0.45f * beat) * Mathf.Lerp(0.2f, 1f, wake));
        heartCore.color = new Color(1f, 1f, 1f, (0.4f + 0.6f * beat) * Mathf.Lerp(0f, 1f, wake));
        glow.color = new Color(c.r, c.g, c.b, (0.18f + 0.30f * beat) * Mathf.Lerp(0f, 1f, wake));
    }
}

// El reflejo de una bocina del otro lado del espejo: transparente, al revés.
public class GhostView : MonoBehaviour
{
    SpeakerController source;
    float mirrorX, t;
    SpriteRenderer frame, cone;

    public static GhostView Create(Transform parent, SpeakerController s, float mirrorX)
    {
        var go = new GameObject("Reflejo");
        go.transform.SetParent(parent, false);
        var g = go.AddComponent<GhostView>();
        g.source = s;
        g.mirrorX = mirrorX;
        g.frame = SpriteFactory.Add(go.transform, "Marco", Res.World("Piezas/bocina_marco", 1.12f), 4, Color.white);
        g.cone = SpriteFactory.Add(go.transform, "Cono", Res.World("Piezas/bocina_cono", 1.12f), 5, Color.white);
        return g;
    }

    public void Tick(float dt)
    {
        t += dt;
        Vector2 p = source.transform.localPosition;
        transform.localPosition = new Vector3(2f * mirrorX - p.x, p.y, 0f);
        float a = 0.42f + 0.10f * Mathf.Sin(t * 3f);
        frame.color = new Color(0.78f, 0.93f, 1f, a);
        cone.color = new Color(0.60f, 0.82f, 1f, a);
    }
}
