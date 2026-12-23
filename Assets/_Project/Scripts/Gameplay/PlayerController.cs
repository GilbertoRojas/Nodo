using System;
using UnityEngine;
using Nodo.Core;

// Sil. No usa la física de Unity: cada cuadro le pregunta al campo qué tan fuerte es el sonido donde está.
public class PlayerController : MonoBehaviour
{
    [Header("Movimiento")]
    // Los números están en Nodo.Core.SilTuning, para que el solver de niveles use los mismos.
    [SerializeField] float maxSpeed = SilTuning.MaxSpeed;
    [SerializeField] float acceleration = 14f;
    [SerializeField] float speedInNode = SilTuning.SpeedInNode;
    [SerializeField] float speedInEdge = SilTuning.SpeedInEdge;
    [SerializeField] float speedInAntinode = SilTuning.SpeedInAntinode;
    [SerializeField] float radius = SilTuning.Radius;
    [SerializeField] float bodySampleRadius = SilTuning.BodySample;

    [Header("Aguante")]
    [SerializeField] float recoverInNode = SilTuning.RecoverInNode;
    [SerializeField] float recoverInEdge = SilTuning.RecoverInEdge;

    public float Endurance { get; private set; }   // de 0 a 1
    public float LocalEnvelope { get; private set; }
    public FieldBand Band { get; private set; }
    public bool IsDead { get; private set; }
    public float Speed { get { return velocity.magnitude; } }
    public event Action Died;

    Vector2 velocity;
    Vector2 spawn;
    Rect bounds = new Rect(-8f, -4.5f, 16f, 9f);
    WallDef[] walls = new WallDef[0];
    SpriteRenderer body;
    SpriteRenderer glow;
    SpriteRenderer barBack;
    SpriteRenderer barFill;
    float pulse;

    void Awake()
    {
        // El cuerpo va en un hijo para poder animarlo sin encoger la barra de aguante.
        var rootSprite = GetComponent<SpriteRenderer>();
        if (rootSprite != null) rootSprite.enabled = false;
        body = SpriteFactory.Add(transform, "Cuerpo", Res.Sprite("spr_sil"), 5, Color.white);
        glow = SpriteFactory.Add(transform, "Brillo", Res.Sprite("spr_particula"), 4, new Color(1f, 1f, 1f, 0.25f));
        glow.transform.localScale = Vector3.one * 3.2f;
        BuildBar();
    }

    public void Place(Vector2 point)
    {
        spawn = point;
        ResetState();
    }

    public void ResetState()
    {
        transform.position = spawn;
        velocity = Vector2.zero;
        Endurance = 0f;
        IsDead = false;
        body.enabled = true;
        glow.enabled = true;
        UpdateBar();
    }

    public void Kill()
    {
        if (IsDead) return;
        IsDead = true;
        if (Died != null) Died();
    }

    public void SetWalls(WallDef[] w) { walls = w != null ? w : new WallDef[0]; }

    public void SetVisible(bool on) { body.enabled = on; glow.enabled = on; }

    public void Tick(Vector2 input, WaveField field, double time, float dt, float damageScale = 1f)
    {
        if (IsDead) return;
        Vector2 pos = transform.position;
        float e = SampleBody(field, pos, time);
        LocalEnvelope = e;
        Band = field.Classify(e);

        float factor = Band == FieldBand.Node ? speedInNode
                     : Band == FieldBand.Edge ? speedInEdge : speedInAntinode;
        Vector2 wish = Vector2.ClampMagnitude(input, 1f) * maxSpeed * factor;
        velocity = Vector2.MoveTowards(velocity, wish, acceleration * dt);

        pos += velocity * dt;
        pos = ResolveWalls(pos);
        pos.x = Mathf.Clamp(pos.x, bounds.xMin + radius, bounds.xMax - radius);
        pos.y = Mathf.Clamp(pos.y, bounds.yMin + radius, bounds.yMax - radius);
        transform.position = pos;

        UpdateEndurance(e, dt, field.Settings, damageScale);
        UpdateBar();
        UpdateLook(dt);
        if (Endurance >= 1f) Kill();
    }

    // El menor valor entre el centro y cuatro puntos alrededor. Perdona por poco.
    float SampleBody(WaveField f, Vector2 p, double t)
    {
        float r = bodySampleRadius;
        float e = f.SampleAt(p.x, p.y, t);
        e = Mathf.Min(e, f.SampleAt(p.x + r, p.y, t));
        e = Mathf.Min(e, f.SampleAt(p.x - r, p.y, t));
        e = Mathf.Min(e, f.SampleAt(p.x, p.y + r, t));
        e = Mathf.Min(e, f.SampleAt(p.x, p.y - r, t));
        return e;
    }

    // Saca a Sil de cualquier muro tocado. Sil es un círculo y el muro un rectángulo.
    Vector2 ResolveWalls(Vector2 p)
    {
        for (int i = 0; i < walls.Length; i++)
        {
            WallDef w = walls[i];
            float xMin = w.X - w.W * 0.5f, xMax = w.X + w.W * 0.5f;
            float yMin = w.Y - w.H * 0.5f, yMax = w.Y + w.H * 0.5f;
            float cx = Mathf.Clamp(p.x, xMin, xMax);
            float cy = Mathf.Clamp(p.y, yMin, yMax);
            Vector2 d = p - new Vector2(cx, cy);
            float dist = d.magnitude;
            if (dist >= radius) continue;
            if (dist > 0.0001f) { p += d / dist * (radius - dist); continue; }
            // el centro quedó dentro del muro, se saca por el lado más cercano
            float left = p.x - xMin, right = xMax - p.x;
            float down = p.y - yMin, up = yMax - p.y;
            float m = Mathf.Min(Mathf.Min(left, right), Mathf.Min(down, up));
            if (m == left) p.x = xMin - radius;
            else if (m == right) p.x = xMax + radius;
            else if (m == down) p.y = yMin - radius;
            else p.y = yMax + radius;
        }
        return p;
    }

    void UpdateEndurance(float e, float dt, FieldSettings s, float damageScale)
    {
        if (Band == FieldBand.Node) Endurance -= recoverInNode * dt;
        else if (Band == FieldBand.Edge) Endurance -= recoverInEdge * dt;
        else
        {
            Endurance += SilTuning.Damage(e, s) * damageScale * dt;
        }
        Endurance = Mathf.Clamp01(Endurance);
    }

    // Sil late suave en silencio y tiembla y se pone naranja cuando hay ruido.
    void UpdateLook(float dt)
    {
        pulse += dt * (Band == FieldBand.Antinode ? 14f : 3f);
        float s = 1f + Mathf.Sin(pulse) * (Band == FieldBand.Antinode ? 0.08f : 0.03f);
        body.transform.localScale = Vector3.one * s;
        Color noise = FieldRenderer.NoiseColor;
        body.color = Color.Lerp(Color.white, noise, Endurance * 0.8f);
        Color g = Color.Lerp(new Color(1f, 1f, 1f, 0.22f), new Color(noise.r, noise.g, noise.b, 0.45f), Endurance);
        glow.color = g;
    }

    void BuildBar()
    {
        barBack = MakeBar("BarBack", new Color(0f, 0f, 0f, 0.7f), 10);
        barFill = MakeBar("BarFill", new Color(0.98f, 0.78f, 0.46f, 1f), 11);
    }

    SpriteRenderer MakeBar(string n, Color c, int order)
    {
        SpriteRenderer sr = SpriteFactory.Add(transform, n, SpriteFactory.WhiteLeft(), order, c);
        sr.transform.localPosition = new Vector3(-0.35f, 0.5f, 0f);
        return sr;
    }

    void UpdateBar()
    {
        bool show = Endurance > 0.01f && !IsDead;
        barBack.enabled = show;
        barFill.enabled = show;
        barBack.transform.localScale = new Vector3(0.7f, 0.08f, 1f);
        barFill.transform.localScale = new Vector3(0.7f * Endurance, 0.08f, 1f);
    }
}
