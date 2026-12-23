using UnityEngine;
using Nodo.Core;

// El eco, el único enemigo. Tres reglas:
// busca el ruido moderado más cercano y se queda ahí comiendo,
// si Sil se le acerca y no está en silencio lo persigue,
// y si el ruido encima de él es demasiado, se sobrecarga y revienta.
// Si pasa mucho tiempo sin ruido se desvanece de hambre.
public class EcoController : MonoBehaviour
{
    [SerializeField] float baseSpeed = 1.1f;
    [SerializeField] float chaseSpeed = 1.9f;
    [SerializeField] float feedBoost = 0.8f;
    [SerializeField] float detectRadius = 3.5f;
    [SerializeField] float searchRadius = 5f;
    [SerializeField] float killRadius = 0.5f;
    [SerializeField] float burstValue = 0.92f;
    [SerializeField] float burstTime = 0.7f;
    [SerializeField] float starveTime = 3f;

    Vector2 home;
    Vector2 target;
    float retarget;
    float overload;
    float starve;
    bool alive = true;
    SpriteRenderer sr;
    WallDef[] walls = new WallDef[0];

    public bool Alive { get { return alive; } }
    public System.Action<EcoController, bool> Vanished; // bool: true si reventó, false si fue de hambre

    public static EcoController Create(Transform parent, EcoDef d, WallDef[] walls)
    {
        var go = new GameObject("Eco");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(d.X, d.Y, 0f);
        var e = go.AddComponent<EcoController>();
        e.sr = SpriteFactory.Add(go.transform, "Cuerpo", Res.Sprite("spr_eco"), 6, Color.white);
        e.home = new Vector2(d.X, d.Y);
        e.target = e.home;
        e.walls = walls ?? new WallDef[0];
        return e;
    }

    public void ResetState()
    {
        transform.localPosition = home;
        target = home;
        alive = true;
        overload = 0f; starve = 0f; retarget = 0f;
        gameObject.SetActive(true);
    }

    void Vanish(bool burst)
    {
        alive = false;
        if (Vanished != null) Vanished(this, burst);
        gameObject.SetActive(false);
    }

    public void Tick(PlayerController player, WaveField field, double time, float dt)
    {
        if (!alive) return;
        Vector2 pos = transform.position;
        float here = field.SampleAt(pos.x, pos.y, time);

        // 1. demasiado ruido encima, revienta
        overload = here >= burstValue ? overload + dt : Mathf.Max(0f, overload - dt);
        if (overload >= burstTime) { Vanish(true); return; }

        // 2. mucho tiempo sin ruido, se desvanece de hambre
        starve = here < field.Settings.EdgeMax ? starve + dt : 0f;
        if (starve >= starveTime) { Vanish(false); return; }

        // 3. persigue a Sil si no está en silencio, si no, busca ruido moderado
        float speed;
        bool chase = !player.IsDead && player.Band != FieldBand.Node &&
                     Vector2.Distance(pos, player.transform.position) < detectRadius;
        if (chase)
        {
            target = player.transform.position;
            speed = chaseSpeed;
        }
        else
        {
            retarget -= dt;
            if (retarget <= 0f)
            {
                retarget = 0.25f;
                float fx, fy;
                if (field.FindNearestCell(pos.x, pos.y, searchRadius, 0.45f, 0.80f, out fx, out fy))
                    target = new Vector2(fx, fy);
            }
            speed = baseSpeed + (here >= field.Settings.EdgeMax ? feedBoost : 0f);
        }

        Vector2 next = Vector2.MoveTowards(pos, target, speed * dt);
        // los ecos tampoco atraviesan muros
        for (int i = 0; i < walls.Length; i++)
            if (walls[i].Contains(next.x, next.y, 0.2f)) { next = pos; retarget = 0f; break; }
        transform.position = next;
        sr.transform.Rotate(0f, 0f, (chase ? 200f : 60f) * dt);
        float glow = 1f + overload * 0.6f;
        sr.transform.localScale = Vector3.one * glow;
        sr.color = Color.Lerp(Color.white, new Color(1f, 0.95f, 0.8f, 1f), overload / burstTime);

        if (!player.IsDead && Vector2.Distance(next, player.transform.position) < killRadius)
            player.Kill();
    }
}
