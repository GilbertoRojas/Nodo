using UnityEngine;
using Nodo.Core;

// Dibuja las crestas de cada bocina como anillos que se alejan, sin mostrar el campo.
// Cresta brillante y valle tenue: donde la cresta de una cruza el valle de la otra hay silencio.
[RequireComponent(typeof(SpriteRenderer))]
public class CrestRenderer : MonoBehaviour
{
    int cols = 320, rows = 180;
    Texture2D tex;
    Color32[] pixels;
    float[][] dist;
    EmitterState[] emitters = new EmitterState[0];
    Color[] colors = new Color[0];
    readonly FieldSettings settings = new FieldSettings();
    public float Alpha = 1f;

    void Awake()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        cols = 192;
        rows = 108;
#endif
        tex = new Texture2D(cols, rows, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;
        pixels = new Color32[cols * rows];
        var sprite = Sprite.Create(tex, new Rect(0, 0, cols, rows), new Vector2(0.5f, 0.5f), cols / 16f, 0, SpriteMeshType.FullRect);
        SpriteFactory.Setup(GetComponent<SpriteRenderer>(), sprite, -80, Color.white);
    }

    void OnDestroy() { if (tex != null) Destroy(tex); }

    public void SetEmitters(EmitterState[] e, Color[] c)
    {
        emitters = e;
        colors = c;
        dist = new float[e.Length][];
        for (int s = 0; s < e.Length; s++)
        {
            dist[s] = new float[cols * rows];
            for (int j = 0; j < rows; j++)
                for (int i = 0; i < cols; i++)
                {
                    float x = (i + 0.5f) / cols * 16f - 8f, y = (j + 0.5f) / rows * 9f - 4.5f;
                    float dx = x - e[s].X, dy = y - e[s].Y;
                    dist[s][j * cols + i] = Mathf.Sqrt(dx * dx + dy * dy);
                }
        }
    }

    public void Redraw(double time)
    {
        int n = cols * rows;
        for (int p = 0; p < n; p++) pixels[p] = new Color32(0, 0, 0, 0);
        for (int s = 0; s < emitters.Length; s++)
        {
            EmitterState e = emitters[s];
            float k = 2f * Mathf.PI * e.Harmonic / settings.BaseWavelength;
            float w = (float)((2.0 * System.Math.PI * settings.BeatHz * e.Harmonic * time) % (2.0 * System.Math.PI));
            float phi = e.PhaseStep * Mathf.PI / 4f + w;
            Color c = colors[s];
            float[] d = dist[s];
            for (int p = 0; p < n; p++)
            {
                float v = Mathf.Cos(phi - k * d[p]);
                float a;
                if (v > 0.9f) a = (v - 0.9f) / 0.1f;                 // cresta brillante
                else if (v < -0.93f) a = (-0.93f - v) / 0.07f * 0.35f; // valle tenue
                else continue;
                float fade = 1f / (1f + d[p] * 0.08f);
                a *= fade * Alpha;
                Color32 old = pixels[p];
                byte r = (byte)Mathf.Min(255, old.r + c.r * 255f * a);
                byte g = (byte)Mathf.Min(255, old.g + c.g * 255f * a);
                byte b = (byte)Mathf.Min(255, old.b + c.b * 255f * a);
                byte al = (byte)Mathf.Min(255, old.a + 255f * a);
                pixels[p] = new Color32(r, g, b, al);
            }
        }
        tex.SetPixels32(pixels);
        tex.Apply(false);
    }
}
