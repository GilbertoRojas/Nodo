using System.Collections.Generic;
using UnityEngine;
using Nodo.Core;

// El eco vive del ruido. Tres reglas:
// busca el ruido moderado más cercano y se queda ahí comiendo,
// si oye a Sil la persigue: en el ruido la oye de lejos, en la orilla de cerca y en silencio no la oye,
// y si el ruido encima de él es demasiado, se sobrecarga y revienta.
// Si pasa mucho tiempo sin ruido se desvanece de hambre.
public class EcoController : MonoBehaviour
{
    const float BaseSpeed = 1.1f, ChaseSpeed = 1.9f, FeedBoost = 0.8f;
    const float HearNoise = 3.5f, HearEdge = 2f, SearchRadius = 5f, KillRadius = 0.5f;
    const float BurstValue = 0.92f, BurstTime = 0.7f, StarveTime = 3f;
    const float Size = 0.98f;

    Vector2 home, target;
    float retarget, overload, starve, t, appear;
    SpriteRenderer glow, body, face;
    List<WallDef> walls;
    Color color;

    public bool Alive { get; private set; }
    public bool Chasing { get; private set; }
    public System.Action<EcoController, bool> Vanished; // true si reventó, false si fue de hambre

    public static EcoController Create(Transform parent, EcoDef d, List<WallDef> walls)
    {
        var go = new GameObject("Eco");
        go.transform.SetParent(parent, false);
        var e = go.AddComponent<EcoController>();
        e.walls = walls;
        e.home = new Vector2(d.X, d.Y);
        e.glow = SpriteFactory.Add(go.transform, "Brillo", Res.World("Piezas/particula", Size * 2.2f), 19, Color.white);
        e.body = SpriteFactory.Add(go.transform, "Cuerpo", null, 20, Color.white);
        e.face = SpriteFactory.Add(go.transform, "Cara", null, 21, Color.white);
        e.Dress(SaveSystem.Data.worn[Catalog.Echo], SaveSystem.Data.echoColor);
        e.ResetState();
        return e;
    }

    public void Dress(int item, int colorIndex)
    {
        string f = Catalog.Items[Catalog.Echo][item].File;
        color = UIKit.Hex(Catalog.EchoColors[colorIndex]);
        body.sprite = Res.World("Ecos/eco_" + f, Size);
        face.sprite = Res.World("Ecos/cara_" + f, Size);
        body.color = color;
    }

    public void ResetState()
    {
        transform.localPosition = home;
        target = home;
        Alive = true;
        Chasing = false;
        overload = starve = retarget = 0f;
        appear = 0f;
        t = home.x * 3f;
        gameObject.SetActive(true);
        Look(0f);
    }

    void Vanish(bool burst)
    {
        Alive = false;
        Chasing = false;
        if (Vanished != null) Vanished(this, burst);
        gameObject.SetActive(false);
    }

    public void Tick(PlayerController player, WaveField field, double time, float dt)
    {
        if (!Alive) return;
        Vector2 pos = transform.position;
        float here = field.SampleAt(pos.x, pos.y, time);

        // 1. demasiado ruido encima: revienta
        overload = here >= BurstValue ? overload + dt : Mathf.Max(0f, overload - dt);
        if (overload >= BurstTime) { Vanish(true); return; }

        // 2. mucho tiempo sin ruido: se desvanece de hambre
        starve = here < field.Settings.EdgeMax ? starve + dt : 0f;
        if (starve >= StarveTime) { Vanish(false); return; }

        // 3. persigue a Sil si la oye; si no, busca ruido moderado
        float speed;
        Vector2 sil = player.Position;
        float hears = player.Band == FieldBand.Node ? 0f : player.Band == FieldBand.Edge ? HearEdge : HearNoise;
        Chasing = !player.IsDead && Vector2.Distance(pos, sil) < hears;
        if (Chasing) { target = sil; speed = ChaseSpeed; }
        else
        {
            retarget -= dt;
            if (retarget <= 0f)
            {
                retarget = 0.25f;
                float fx, fy;
                if (field.FindNearestCell(pos.x, pos.y, SearchRadius, 0.45f, 0.80f, out fx, out fy)) target = new Vector2(fx, fy);
            }
            speed = BaseSpeed + (here >= field.Settings.EdgeMax ? FeedBoost : 0f);
        }

        Vector2 next = Vector2.MoveTowards(pos, target, speed * dt);
        for (int i = 0; i < walls.Count; i++) if (walls[i].Contains(next.x, next.y, 0.2f)) { next = pos; retarget = 0f; break; }
        transform.position = next;
        Look(dt);
        if (!player.IsDead && Vector2.Distance(next, sil) < KillRadius) player.Kill("eco");
    }

    // Se menea, tiembla cuando persigue y se infla antes de reventar.
    void Look(float dt)
    {
        t += dt;
        appear = Mathf.MoveTowards(appear, 1f, dt * 2.5f);
        float hungry = Mathf.Clamp01(starve / StarveTime), full = Mathf.Clamp01(overload / BurstTime);
        float beat = 1f + Mathf.Sin(t * (Chasing ? 17f : 5f)) * (Chasing ? 0.07f : 0.045f);
        float s = UiTween.Back(appear) * beat * (1f + full * 0.45f) * (1f - hungry * 0.35f);
        transform.localScale = new Vector3(s * (2f - beat), s, 1f);
        body.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 2.3f) * 9f);
        face.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 1.7f) * 4f);
        face.transform.localPosition = Chasing ? new Vector3(Mathf.Sin(t * 43f), Mathf.Cos(t * 39f), 0f) * 0.02f : Vector3.zero;
        Color c = Color.Lerp(color, new Color(1f, 0.96f, 0.82f), full);
        float a = 1f - hungry * 0.7f;
        body.color = new Color(c.r, c.g, c.b, a);
        face.color = new Color(1f, 1f, 1f, a);
        glow.color = new Color(color.r, color.g, color.b, (Chasing ? 0.65f : 0.38f) * a);
    }
}
