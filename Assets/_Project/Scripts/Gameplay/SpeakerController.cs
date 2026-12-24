using System;
using UnityEngine;
using Nodo.Core;

// Una bocina. Tiene riel (o es fija), tono de 1 a 4 y desfase de 0 a 7 pasos de 45 grados.
// El color del aro dice qué es: ámbar se puede ajustar, gris es fija, violeta se mueve sola y coral se prende y se apaga.
public class SpeakerController : MonoBehaviour
{
    static readonly Color Amber = new Color(1f, 0.78f, 0.34f), Grey = new Color(0.62f, 0.66f, 0.75f), Violet = new Color(0.72f, 0.61f, 1f), Coral = new Color(1f, 0.48f, 0.36f);
    const float Size = 1.12f;

    SpeakerDef def;
    SpriteRenderer glow, frame, cone, cap, ring, arrows, hintMark;
    readonly SpriteRenderer[] leds = new SpriteRenderer[4];
    Transform needle;
    SpriteRenderer needleBar;
    float tBeforeDrag, pulse, lastT, scale;
    bool selected, awake = true;

    public bool CanMove { get; private set; }
    public bool CanTune { get; private set; }
    public bool CanPhase { get; private set; }
    public int Harmonic { get; private set; }
    public int PhaseStep { get; private set; }
    public float T { get; private set; }
    public float Amplitude { get { return awake ? def.Amplitude : 0f; } }
    public SpeakerDef Def { get { return def; } }
    public bool HasRail { get { return def.HasRail; } }
    public bool IsInteractive { get { return awake && !def.Locked && ((CanMove && HasRail) || CanTune || CanPhase); } }
    public bool Dragging { get; private set; }
    public float RailSpeed { get; private set; }         // qué tan rápido la arrastran, para el sonido
    public Vector2 Position { get { return transform.position; } }

    // Avisa cada ajuste: "mover", "tono" o "fase". Lo usa el contador de ajustes y el sonido.
    public event Action<SpeakerController, string> Adjusted;

    public EmitterState State { get { return new EmitterState(transform.position.x, transform.position.y, Harmonic, PhaseStep, Amplitude); } }

    public static SpeakerController Create(Transform parent, SpeakerDef d, string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var s = go.AddComponent<SpeakerController>();
        s.Init(d);
        return s;
    }

    void Init(SpeakerDef d)
    {
        def = d;
        scale = Mathf.Lerp(0.72f, 1f, Mathf.Clamp01(d.Amplitude));
        if (d.HasRail) BuildRail();
        glow = SpriteFactory.Add(transform, "Brillo", Res.World("Piezas/particula", Size * 2.3f), 3, new Color(1f, 1f, 1f, 0.25f));
        frame = SpriteFactory.Add(transform, "Marco", Res.World("Piezas/bocina_marco", Size), 4, Color.white);
        cone = SpriteFactory.Add(transform, "Cono", Res.World("Piezas/bocina_cono", Size), 5, Color.white);
        cap = SpriteFactory.Add(transform, "Tapa", Res.World("Piezas/bocina_tapa", Size), 6, Color.white);
        needle = new GameObject("Fase").transform;
        needle.SetParent(transform, false);
        needleBar = SpriteFactory.Add(needle, "Raya", SpriteFactory.WhiteLeft(), 7, new Color(0.05f, 0.07f, 0.12f, 0.95f));
        needleBar.transform.localScale = new Vector3(0.40f * scale, 0.065f, 1f);
        ring = SpriteFactory.Add(transform, "Seleccion", Res.World("Piezas/anillo", Size * 1.22f), 8, Color.white);
        ring.enabled = false;
        arrows = SpriteFactory.Add(transform, "Flechas", Res.World("Piezas/flechas", Size * 1.62f), 8, Color.white);
        if (d.HasRail) arrows.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.BY - d.AY, d.BX - d.AX) * Mathf.Rad2Deg);
        for (int i = 0; i < 4; i++) leds[i] = SpriteFactory.Add(transform, "Tono " + (i + 1), Res.World("Piezas/bocina_tapa", 0.72f), 9, new Color(1f, 0.86f, 0.45f));
        ResetState();
    }

    public void Configure(bool move, bool tune, bool phase)
    {
        CanMove = move && def.HasRail && !def.Locked;
        CanTune = tune && !def.Locked;
        CanPhase = phase && !def.Locked;
        ResetState();
    }

    // Las bocinas del jefe final duermen hasta que les toca.
    public void SetAwake(bool on) { awake = on; UpdateLook(); }

    public void ResetState()
    {
        Harmonic = Mathf.Clamp(def.Harmonic, 1, 4);
        PhaseStep = ((def.Phase % 8) + 8) % 8;
        Dragging = false;
        SetT(def.StartT);
        lastT = T;
        SetSelected(false);
        UpdateLook();
    }

    // Pone la bocina en una configuración concreta.
    public void ForceState(float t, int harmonic, int phase)
    {
        Harmonic = Mathf.Clamp(harmonic, 1, 4);
        PhaseStep = ((phase % 8) + 8) % 8;
        SetT(t);
        lastT = T;
        UpdateLook();
    }

    public void SetT(float t)
    {
        T = Mathf.Clamp01(t);
        if (def.Notches > 1) { float steps = def.Notches - 1; T = Mathf.Round(T * steps) / steps; }
        else if (def.Snap > 0f && def.HasRail)
        {
            float snap = def.Snap / new Vector2(def.BX - def.AX, def.BY - def.AY).magnitude;
            if (T > 1f - snap) T = 1f; else if (T < snap) T = 0f;
        }
        transform.localPosition = new Vector3(def.PosX(T), def.PosY(T), 0f);
    }

    public int Notch { get { return def.Notches > 1 ? Mathf.RoundToInt(T * (def.Notches - 1)) : -1; } }

    public void BeginDrag() { tBeforeDrag = T; Dragging = CanMove; }

    public void DragTo(Vector2 world)
    {
        if (!CanMove) return;
        Vector2 a = new Vector2(def.AX, def.AY), ab = new Vector2(def.BX, def.BY) - a;
        SetT(Vector2.Dot(world - a, ab) / ab.sqrMagnitude);
    }

    public void EndDrag()
    {
        if (!Dragging) return;
        Dragging = false;
        if (Mathf.Abs(T - tBeforeDrag) > 0.001f) Notify("mover");
    }

    public void SetHarmonic(int h)
    {
        if (!CanTune) return;
        h = Mathf.Clamp(h, 1, 4);
        if (h == Harmonic) return;
        Harmonic = h;
        pulse = 1f;
        UpdateLook();
        Notify("tono");
    }

    public void ChangePhase(int delta)
    {
        if (!CanPhase) return;
        PhaseStep = ((PhaseStep + delta) % 8 + 8) % 8;
        pulse = 0.7f;
        UpdateLook();
        Notify("fase");
    }

    void Notify(string kind) { if (Adjusted != null) Adjusted(this, kind); }

    public void SetSelected(bool on)
    {
        selected = on;
        if (ring != null) ring.enabled = on;
        if (on) pulse = 0.6f;
    }

    // Marca de la pista: un punto sobre el riel donde va la bocina.
    public void ShowHint(float t)
    {
        if (hintMark == null) hintMark = SpriteFactory.Add(transform.parent, "Pista", Res.World("Piezas/marca", 0.9f), 10, new Color(1f, 0.9f, 0.55f, 0.95f));
        if (def.Notches > 1) t = Mathf.Round(t * (def.Notches - 1)) / (def.Notches - 1);
        hintMark.transform.localPosition = new Vector3(def.PosX(t), def.PosY(t), 0f);
        hintMark.enabled = true;
    }

    public void HideHint() { if (hintMark != null) hintMark.enabled = false; }

    Color Kind { get { return !awake ? new Color(0.32f, 0.34f, 0.42f) : def.IsDrift ? Violet : def.IsPulse ? Coral : IsInteractive ? Amber : Grey; } }

    void UpdateLook()
    {
        if (frame == null) return;
        frame.color = Kind;
        cone.color = awake ? new Color(0.36f, 0.68f, 1f) : new Color(0.25f, 0.27f, 0.34f);
        cap.color = awake ? Color.white : new Color(0.4f, 0.42f, 0.5f);
        arrows.enabled = IsInteractive && CanMove;
        needle.localRotation = Quaternion.Euler(0f, 0f, 90f - PhaseStep * 45f);
        needleBar.enabled = awake && (CanPhase || def.Phase != 0);
        for (int i = 0; i < 4; i++)
        {
            leds[i].enabled = awake && i < Harmonic;
            float a = (-90f + (i - (Harmonic - 1) * 0.5f) * 25f) * Mathf.Deg2Rad;
            leds[i].transform.localPosition = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * 0.60f * scale;
        }
    }

    // El cono empuja al mismo ritmo que la onda que sale de él: lo que se ve es lo que suena.
    public void Animate(double clock, float beatHz, float dt)
    {
        if (def.IsDrift) transform.localPosition = new Vector3(def.PosX(def.DriftT(clock)), def.PosY(def.DriftT(clock)), 0f);
        float level = awake ? def.PulseLevel(clock) : 0f;
        double w = 2.0 * Math.PI * (beatHz * Harmonic * clock) + PhaseStep * Math.PI / 4.0;
        float push = (float)Math.Cos(w) * level;
        pulse = Mathf.MoveTowards(pulse, 0f, dt * 3.2f);
        float s = scale * (1f + pulse * 0.16f);
        frame.transform.localScale = Vector3.one * s;
        cone.transform.localScale = Vector3.one * s * (1f + push * 0.075f);
        cap.transform.localScale = Vector3.one * s * (1f + push * 0.22f);
        Color k = Kind;
        glow.color = new Color(k.r, k.g, k.b, (0.16f + 0.18f * Mathf.Max(0f, push)) * (awake ? 1f : 0f) + (selected ? 0.3f : 0f));
        if (def.IsPulse)
        {
            cone.color = Color.Lerp(new Color(0.22f, 0.24f, 0.32f), new Color(1f, 0.55f, 0.4f), level);
            frame.color = Color.Lerp(new Color(0.45f, 0.36f, 0.4f), Coral, level);
        }
        if (selected) ring.transform.Rotate(0f, 0f, 50f * dt);
        if (arrows.enabled)
        {
            float b = 1f + Mathf.Sin(Time.unscaledTime * 4f) * 0.035f;
            arrows.transform.localScale = new Vector3(b, 1f, 1f);
            arrows.color = new Color(1f, 1f, 1f, selected ? 1f : 0.75f);
        }
        RailSpeed = dt > 0f ? Mathf.Abs(T - lastT) / dt * (def.HasRail ? 10f : 0f) : 0f;
        lastT = T;
    }

    void BuildRail()
    {
        Vector2 a = new Vector2(def.AX, def.AY), b = new Vector2(def.BX, def.BY);
        float len = (b - a).magnitude, ang = Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg;
        var rail = new GameObject("Riel").transform;
        rail.SetParent(transform.parent, false);
        rail.localPosition = (a + b) * 0.5f;
        rail.localRotation = Quaternion.Euler(0f, 0f, ang);
        bool locked = def.Locked;
        Sprite box = Res.Sliced("UI/caja_plana", 40f, 220f);
        SpriteFactory.AddSliced(rail, "Cama", box, 0, new Color(0.03f, 0.045f, 0.08f, locked ? 0.55f : 0.82f), new Vector2(len + 0.46f, 0.36f));
        SpriteFactory.AddSliced(rail, "Guía", box, 1, locked ? new Color(0.72f, 0.61f, 1f, 0.55f) : new Color(0.93f, 0.88f, 0.74f, 0.95f), new Vector2(len + 0.24f, 0.13f));
        // muescas: las de los retos son donde se puede parar; en un riel continuo solo marcan distancia
        int marks = def.Notches > 1 ? def.Notches : Mathf.Max(2, Mathf.RoundToInt(len / 0.8f) + 1);
        for (int i = 0; i < marks; i++)
        {
            float t = i / (float)(marks - 1);
            bool end = i == 0 || i == marks - 1;
            SpriteRenderer m = SpriteFactory.Add(rail, "Muesca", SpriteFactory.WhiteCentered(), 2, new Color(0.03f, 0.045f, 0.08f, end ? 0.95f : 0.6f));
            m.transform.localPosition = new Vector3((t - 0.5f) * len, 0f, 0f);
            m.transform.localScale = new Vector3(end ? 0.06f : 0.035f, end ? 0.24f : 0.13f, 1f);
        }
    }
}
