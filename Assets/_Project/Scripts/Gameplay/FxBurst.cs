using UnityEngine;
using Nodo.Core;

// Partículas sencillas: un puñado de puntos que salen disparados y se desvanecen.
public class FxBurst : MonoBehaviour
{
    SpriteRenderer[] parts;
    Vector2[] vel;
    float life = 0.7f, t;

    public static void Spawn(Vector2 pos, Color color, int count = 14, float speed = 3f)
    {
        var go = new GameObject("Destello");
        go.transform.position = pos;
        var fx = go.AddComponent<FxBurst>();
        fx.parts = new SpriteRenderer[count];
        fx.vel = new Vector2[count];
        for (int i = 0; i < count; i++)
        {
            fx.parts[i] = SpriteFactory.Add(go.transform, "p", Res.Sprite("spr_particula"), 12, color);
            float a = (i / (float)count) * Mathf.PI * 2f + Random.Range(-0.2f, 0.2f);
            fx.vel[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * speed * Random.Range(0.5f, 1f);
        }
    }

    void Update()
    {
        t += Time.deltaTime;
        float k = 1f - t / life;
        for (int i = 0; i < parts.Length; i++)
        {
            parts[i].transform.localPosition += (Vector3)(vel[i] * Time.deltaTime);
            vel[i] *= 1f - 3f * Time.deltaTime;
            Color c = parts[i].color;
            c.a = Mathf.Clamp01(k);
            parts[i].color = c;
            parts[i].transform.localScale = Vector3.one * (0.5f + k * 0.5f);
        }
        if (t >= life) Destroy(gameObject);
    }
}
