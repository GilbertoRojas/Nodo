using UnityEngine;

// Partículas y anillos. Hay un número fijo de piezas que se reciclan, así no se crea basura mientras se juega.
public class Fx : MonoBehaviour
{
    public static Fx I;
    const int Max = 180;

    struct Bit
    {
        public bool On, Ring;
        public Vector2 Pos, Vel;
        public float T, Life, Size0, Size1, Drag, Spin, Lift;
        public Color Color;
    }

    readonly Bit[] bits = new Bit[Max];
    readonly SpriteRenderer[] rends = new SpriteRenderer[Max];
    int next;
    Sprite dot, ring, star, note;

    void Awake()
    {
        I = this;
        dot = Res.World("Piezas/particula", 1f);
        ring = Res.World("Piezas/onda", 2f);   // mide 2: su radio es 1
        star = Res.World("Piezas/chispa", 1f);
        note = Res.World("Piezas/nota", 1f);
        for (int i = 0; i < Max; i++)
        {
            rends[i] = SpriteFactory.Add(transform, "Bit", dot, 40, Color.clear);
            rends[i].enabled = false;
        }
    }

    public void Clear() { for (int i = 0; i < Max; i++) { bits[i].On = false; rends[i].enabled = false; } }

    int Take(Sprite s, Vector2 pos, Color c, float life, float size0, float size1, int order)
    {
        int i = next;
        next = (next + 1) % Max;
        bits[i] = new Bit { On = true, Pos = pos, Color = c, Life = life, Size0 = size0, Size1 = size1 };
        rends[i].sprite = s;
        rends[i].sortingOrder = order;
        rends[i].enabled = true;
        rends[i].transform.localRotation = Quaternion.identity;
        Draw(i);
        return i;
    }

    // Un puñado de puntos que salen disparados.
    public void Burst(Vector2 pos, Color c, int count, float speed, float size = 0.28f, bool stars = false)
    {
        for (int k = 0; k < count; k++)
        {
            float a = (k + Random.value) / count * Mathf.PI * 2f, v = speed * Random.Range(0.35f, 1f);
            int i = Take(stars ? star : dot, pos, c, Random.Range(0.45f, 0.85f), size * Random.Range(0.6f, 1.2f), 0f, 40);
            bits[i].Vel = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * v;
            bits[i].Drag = 3f;
            bits[i].Spin = stars ? Random.Range(-260f, 260f) : 0f;
        }
    }

    // Un anillo que crece y se borra.
    public void Ring(Vector2 pos, Color c, float r0, float r1, float life, int order = 38)
    {
        int i = Take(ring, pos, c, life, r0, r1, order);
        bits[i].Ring = true;
    }

    // Lo que Sil va dejando al caminar. kind es la pieza de Estela del Taller.
    public void Trail(int kind, Vector2 pos, Color c)
    {
        int i;
        switch (kind)
        {
            case 1: i = Take(ring, pos + Random.insideUnitCircle * 0.12f, c, 0.9f, 0.05f, 0.13f, 28); bits[i].Lift = 0.7f; bits[i].Ring = true; break;
            case 2: i = Take(ring, pos, new Color(c.r, c.g, c.b, 0.7f), 0.7f, 0.08f, 0.55f, 28); bits[i].Ring = true; break;
            case 3: i = Take(note, pos + Random.insideUnitCircle * 0.1f, c, 1.0f, 0.34f, 0.22f, 28); bits[i].Lift = 0.9f; bits[i].Spin = Random.Range(-60f, 60f); break;
            case 4: i = Take(star, pos + Random.insideUnitCircle * 0.2f, c, 0.7f, 0.30f, 0f, 28); bits[i].Spin = 220f; break;
            default: i = Take(dot, pos + Random.insideUnitCircle * 0.1f, new Color(c.r, c.g, c.b, 0.55f), 0.55f, 0.34f, 0.05f, 28); break;
        }
    }

    // Chispitas que flotan hacia un punto (recoger una chispa, ganar).
    public void Gather(Vector2 from, Vector2 to, Color c, int count)
    {
        for (int k = 0; k < count; k++)
        {
            Vector2 p = from + Random.insideUnitCircle * 0.5f;
            float life = Random.Range(0.35f, 0.6f);
            int i = Take(star, p, c, life, 0.26f, 0.08f, 41);
            bits[i].Vel = (to - p) / life;
            bits[i].Spin = 300f;
        }
    }

    void Draw(int i)
    {
        Bit b = bits[i];
        float k = Mathf.Clamp01(b.T / b.Life);
        Color c = b.Color;
        c.a *= b.Ring ? (1f - k) : 1f - k * k;
        rends[i].color = c;
        float ease = b.Ring ? 1f - (1f - k) * (1f - k) : k;
        rends[i].transform.position = b.Pos;
        rends[i].transform.localScale = Vector3.one * Mathf.Lerp(b.Size0, b.Size1, ease);
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        for (int i = 0; i < Max; i++)
        {
            if (!bits[i].On) continue;
            bits[i].T += dt;
            if (bits[i].T >= bits[i].Life) { bits[i].On = false; rends[i].enabled = false; continue; }
            bits[i].Vel *= Mathf.Max(0f, 1f - bits[i].Drag * dt);
            bits[i].Pos += bits[i].Vel * dt + Vector2.up * bits[i].Lift * dt;
            if (bits[i].Spin != 0f) rends[i].transform.Rotate(0f, 0f, bits[i].Spin * dt);
            Draw(i);
        }
    }
}
