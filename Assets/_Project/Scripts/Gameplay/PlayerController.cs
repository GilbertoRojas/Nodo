using System;
using System.Collections.Generic;
using UnityEngine;
using Nodo.Core;

// Sil. No usa la física de Unity: cada cuadro le pregunta al campo qué tan fuerte es el sonido donde está.
// Los números (velocidad, daño, radio) están en Nodo.Core.SilTuning, para que el solver de niveles use los mismos.
public class PlayerController : MonoBehaviour
{
    const float Acceleration = 14f;

    public float Endurance { get; private set; }      // de 0 a 1. Si se llena, pierde
    public float LocalEnvelope { get; private set; }  // qué tan fuerte suena donde está
    public FieldBand Band { get; private set; }
    public bool IsDead { get; private set; }
    public Vector2 Velocity { get; private set; }
    public float Speed { get { return Velocity.magnitude; } }
    public Vector2 Position { get { return transform.position; } set { transform.position = value; } }
    public SilView View { get; private set; }
    public event Action<string> Died;                 // con la causa: ruido, eco, centinela, ola

    readonly List<WallDef> solid = new List<WallDef>();
    Vector2 spawn;
    float halfWidth = 8f;
    const float HalfHeight = LevelDef.Height * 0.5f;

    public static PlayerController Create(Transform parent)
    {
        var go = new GameObject("Sil");
        go.transform.SetParent(parent, false);
        var p = go.AddComponent<PlayerController>();
        p.View = SilView.Create(go.transform, 1.34f, 32);
        return p;
    }

    public void Place(Vector2 point, float width)
    {
        spawn = point;
        halfWidth = width * 0.5f;
        ResetState();
    }

    public void ResetState()
    {
        transform.position = spawn;
        Velocity = Vector2.zero;
        Endurance = 0f;
        LocalEnvelope = 0f;
        IsDead = false;
        View.SetVisible(true);
        View.Pop();
    }

    public void Kill(string cause)
    {
        if (IsDead) return;
        IsDead = true;
        Velocity = Vector2.zero;
        View.SetVisible(false);
        if (Died != null) Died(cause);
    }

    // Los muros fijos y, si las hay, las compuertas que están cerradas en este momento.
    public void ClearSolids() { solid.Clear(); }
    public void AddSolid(WallDef w) { solid.Add(w); }

    public void Tick(Vector2 input, WaveField field, double time, float dt, float damageScale)
    {
        if (IsDead) return;
        Vector2 pos = transform.position;
        float e = SampleBody(field, pos, time);
        LocalEnvelope = e;
        Band = field.Classify(e);

        // en el silencio corre, en la orilla se frena y en el ruido avanza a la fuerza
        float factor = Band == FieldBand.Node ? SilTuning.SpeedInNode : Band == FieldBand.Edge ? SilTuning.SpeedInEdge : SilTuning.SpeedInAntinode;
        Vector2 wish = Vector2.ClampMagnitude(input, 1f) * SilTuning.MaxSpeed * factor;
        Velocity = Vector2.MoveTowards(Velocity, wish, Acceleration * dt);

        Vector2 next = Resolve(pos + Velocity * dt);
        next.x = Mathf.Clamp(next.x, -halfWidth + SilTuning.Radius, halfWidth - SilTuning.Radius);
        next.y = Mathf.Clamp(next.y, -HalfHeight + SilTuning.Radius, HalfHeight - SilTuning.Radius);
        transform.position = next;

        if (Band == FieldBand.Node) Endurance -= SilTuning.RecoverInNode * dt;
        else if (Band == FieldBand.Edge) Endurance -= SilTuning.RecoverInEdge * dt;
        else Endurance += SilTuning.Damage(e, field.Settings) * damageScale * dt;
        Endurance = Mathf.Clamp01(Endurance);
        if (Endurance >= 1f) Kill("ruido");
    }

    // La parte visual va aparte, para que siga viva aunque el juego esté en cámara lenta.
    public void Animate(float dt) { if (!IsDead) View.Tick(Velocity, LocalEnvelope, Endurance, dt); }

    // El menor valor entre el centro y cuatro puntos alrededor. Perdona por poco.
    static float SampleBody(WaveField f, Vector2 p, double t)
    {
        const float r = SilTuning.BodySample;
        float e = f.SampleAt(p.x, p.y, t);
        e = Mathf.Min(e, f.SampleAt(p.x + r, p.y, t));
        e = Mathf.Min(e, f.SampleAt(p.x - r, p.y, t));
        e = Mathf.Min(e, f.SampleAt(p.x, p.y + r, t));
        e = Mathf.Min(e, f.SampleAt(p.x, p.y - r, t));
        return e;
    }

    // Saca a Sil de cualquier muro tocado. Sil es un círculo y el muro un rectángulo.
    Vector2 Resolve(Vector2 p)
    {
        const float radius = SilTuning.Radius;
        for (int i = 0; i < solid.Count; i++)
        {
            WallDef w = solid[i];
            float xMin = w.X - w.W * 0.5f, xMax = w.X + w.W * 0.5f, yMin = w.Y - w.H * 0.5f, yMax = w.Y + w.H * 0.5f;
            Vector2 d = p - new Vector2(Mathf.Clamp(p.x, xMin, xMax), Mathf.Clamp(p.y, yMin, yMax));
            float dist = d.magnitude;
            if (dist >= radius) continue;
            if (dist > 0.0001f) { p += d / dist * (radius - dist); continue; }
            // el centro quedó dentro del muro: se saca por el lado más cercano
            float left = p.x - xMin, right = xMax - p.x, down = p.y - yMin, up = yMax - p.y;
            float m = Mathf.Min(Mathf.Min(left, right), Mathf.Min(down, up));
            if (m == left) p.x = xMin - radius;
            else if (m == right) p.x = xMax + radius;
            else if (m == down) p.y = yMin - radius;
            else p.y = yMax + radius;
        }
        return p;
    }
}
