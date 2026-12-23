using System;
using UnityEngine;
using Nodo.Core;

// Una bocina. Se crea por código a partir de un SpeakerDef.
// Tiene riel (o es fija), tono de 1 a 4 y desfase de 0 a 7 pasos de 45 grados.
// Los puntitos alrededor dicen el tono y la rayita dice el desfase.
public class SpeakerController : MonoBehaviour
{
    SpeakerDef def;
    SpriteRenderer body;
    SpriteRenderer ring;
    SpriteRenderer hintMark;
    Transform needle;
    SpriteRenderer[] dots = new SpriteRenderer[4];
    float tBeforeDrag;
    bool dragging;
    float anim;

    public bool CanMove { get; private set; }
    public bool CanTune { get; private set; }
    public bool CanPhase { get; private set; }
    public int Harmonic { get; private set; }
    public int PhaseStep { get; private set; }
    public float T { get; private set; }
    public float Amplitude { get { return def.Amplitude; } }
    public SpeakerDef Def { get { return def; } }
    public bool HasRail { get { return def.HasRail; } }
    public bool IsInteractive { get { return (CanMove && HasRail) || CanTune || CanPhase; } }
    public bool Dragging { get { return dragging; } }

    // Avisa cada ajuste: "mover", "tono" o "fase". Lo usa el contador de ajustes y el sonido.
    public event Action<SpeakerController, string> Adjusted;

    public EmitterState State
    {
        get
        {
            Vector3 p = transform.position;
            return new EmitterState(p.x, p.y, Harmonic, PhaseStep, def.Amplitude);
        }
    }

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
        body = SpriteFactory.Add(transform, "Cuerpo", Res.Sprite("spr_bocina"), 3, Color.white);
        float sz = Mathf.Lerp(0.7f, 1f, Mathf.Clamp01(d.Amplitude));
        body.transform.localScale = Vector3.one * sz;
        ring = SpriteFactory.Add(transform, "Anillo", Res.Sprite("spr_anillo"), 4, new Color(1f, 1f, 1f, 0.9f));
        ring.enabled = false;

        var n = new GameObject("Fase");
        n.transform.SetParent(transform, false);
        needle = n.transform;
        SpriteRenderer line = SpriteFactory.Add(needle, "Raya", SpriteFactory.WhiteLeft(), 4, new Color(0.95f, 0.94f, 0.91f, 0.95f));
        line.transform.localScale = new Vector3(0.36f * sz, 0.05f, 1f);

        for (int i = 0; i < 4; i++)
        {
            dots[i] = SpriteFactory.Add(transform, "Tono" + (i + 1), Res.Sprite("spr_particula"), 4, new Color(0.98f, 0.78f, 0.46f, 1f));
            dots[i].transform.localScale = Vector3.one * 0.55f;
        }

        if (d.HasRail) BuildRailVisual();
        ResetState();
    }

    public void Configure(bool move, bool tune, bool phase)
    {
        CanMove = move && def.HasRail;
        CanTune = tune;
        CanPhase = phase;
        ResetState();
        body.color = IsInteractive ? Color.white : new Color(0.75f, 0.78f, 0.85f, 1f);
    }

    public void ResetState()
    {
        Harmonic = Mathf.Clamp(def.Harmonic, 1, 4);
        PhaseStep = ((def.Phase % 8) + 8) % 8;
        dragging = false;
        SetT(def.StartT);
        SetSelected(false);
        UpdateLook();
    }

    // Pone la bocina en una configuración concreta (la usan los modos de reto).
    public void ForceState(float t, int harmonic, int phase)
    {
        Harmonic = Mathf.Clamp(harmonic, 1, 4);
        PhaseStep = ((phase % 8) + 8) % 8;
        SetT(t);
        UpdateLook();
    }

    public void SetT(float t)
    {
        T = Mathf.Clamp01(t);
        if (def.Notches > 1)
        {
            float steps = def.Notches - 1;
            T = Mathf.Round(T * steps) / steps;
        }
        else if (def.Snap > 0f && def.HasRail)
        {
            float len = new Vector2(def.BX - def.AX, def.BY - def.AY).magnitude;
            float snap = def.Snap / len;
            if (T > 1f - snap) T = 1f;
            else if (T < snap) T = 0f;
        }
        transform.localPosition = new Vector3(def.PosX(T), def.PosY(T), 0f);
    }

    public int Notch
    {
        get { return def.Notches > 1 ? Mathf.RoundToInt(T * (def.Notches - 1)) : -1; }
    }

    public void BeginDrag()
    {
        tBeforeDrag = T;
        dragging = true;
    }

    public void DragTo(Vector2 world)
    {
        if (!CanMove) return;
        Vector2 a = new Vector2(def.AX, def.AY), b = new Vector2(def.BX, def.BY);
        Vector2 ab = b - a;
        SetT(Vector2.Dot(world - a, ab) / ab.sqrMagnitude);
    }

    public void EndDrag()
    {
        if (!dragging) return;
        dragging = false;
        if (Mathf.Abs(T - tBeforeDrag) > 0.001f) Notify("mover");
    }

    public void SetHarmonic(int h)
    {
        if (!CanTune) return;
        h = Mathf.Clamp(h, 1, 4);
        if (h == Harmonic) return;
        Harmonic = h;
        UpdateLook();
        Notify("tono");
    }

    public void ChangePhase(int delta)
    {
        if (!CanPhase) return;
        PhaseStep = ((PhaseStep + delta) % 8 + 8) % 8;
        UpdateLook();
        Notify("fase");
    }

    void Notify(string kind)
    {
        if (Adjusted != null) Adjusted(this, kind);
    }

    public void SetSelected(bool on) { if (ring != null) ring.enabled = on; }

    // Marca de la pista: un punto sobre el riel donde va la bocina.
    public void ShowHint(float t)
    {
        if (hintMark == null)
        {
            hintMark = SpriteFactory.Add(transform.parent, "Pista", Res.Sprite("spr_marca"), 9, new Color(1f, 1f, 1f, 0.7f));
        }
        float steps = def.Notches > 1 ? def.Notches - 1 : 0;
        if (steps > 0) t = Mathf.Round(t * steps) / steps;
        hintMark.transform.localPosition = new Vector3(def.PosX(t), def.PosY(t), 0f);
        hintMark.enabled = true;
    }

    public void HideHint() { if (hintMark != null) hintMark.enabled = false; }

    void UpdateLook()
    {
        if (needle != null) needle.localRotation = Quaternion.Euler(0f, 0f, 90f - PhaseStep * 45f);
        for (int i = 0; i < 4; i++)
        {
            if (dots[i] == null) continue;
            bool on = i < Harmonic;
            dots[i].enabled = on;
            // los puntitos se reparten en un arco abajo de la bocina
            float ang = (-90f + (i - (Harmonic - 1) * 0.5f) * 26f) * Mathf.Deg2Rad;
            dots[i].transform.localPosition = new Vector3(Mathf.Cos(ang), Mathf.Sin(ang), 0f) * 0.52f;
        }
    }

    void Update()
    {
        // late al ritmo de su tono, para que se vea que suena
        anim += Time.deltaTime * (1.2f + Harmonic * 0.9f);
        float s = 1f + Mathf.Sin(anim * Mathf.PI * 2f) * 0.04f;
        float baseSize = Mathf.Lerp(0.7f, 1f, Mathf.Clamp01(def.Amplitude));
        if (body != null) body.transform.localScale = Vector3.one * baseSize * s;
    }

    void BuildRailVisual()
    {
        Vector2 a = new Vector2(def.AX, def.AY), b = new Vector2(def.BX, def.BY);
        SpriteRenderer sr = SpriteFactory.Add(transform.parent, "Riel", SpriteFactory.WhiteCentered(), 1, new Color(0.62f, 0.64f, 0.67f, 0.9f));
        sr.transform.localPosition = (a + b) * 0.5f;
        float ang = Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg;
        sr.transform.localRotation = Quaternion.Euler(0f, 0f, ang);
        sr.transform.localScale = new Vector3((b - a).magnitude, 0.07f, 1f);

        // topes en los extremos y muescas si el riel las tiene
        int marks = def.Notches > 1 ? def.Notches : 2;
        for (int i = 0; i < marks; i++)
        {
            float t = marks == 1 ? 0f : i / (float)(marks - 1);
            bool end = i == 0 || i == marks - 1;
            SpriteRenderer m = SpriteFactory.Add(transform.parent, "Muesca", SpriteFactory.WhiteCentered(), 1,
                                                 new Color(0.75f, 0.77f, 0.8f, end ? 1f : 0.6f));
            m.transform.localPosition = Vector2.Lerp(a, b, t);
            m.transform.localRotation = Quaternion.Euler(0f, 0f, ang);
            m.transform.localScale = new Vector3(0.05f, end ? 0.3f : 0.18f, 1f);
        }
    }
}
