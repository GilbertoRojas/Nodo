using UnityEngine;
using Nodo.Core;

// Dibuja el patrón objetivo de Copia la onda como contorno encima del campo del jugador.
// El contorno es la orilla de las zonas en silencio del objetivo, y por dentro lleva un velo muy tenue.
[RequireComponent(typeof(SpriteRenderer))]
public class TargetRenderer : MonoBehaviour
{
    public WaveField Target { get; private set; }

    Texture2D tex;
    Color32[] pixels;
    int cols, rows;
    static readonly Color32 Line = new Color32(241, 239, 232, 235);
    static readonly Color32 Fill = new Color32(241, 239, 232, 34);
    static readonly Color32 Clear = new Color32(0, 0, 0, 0);

    public void Init(int c, int r)
    {
        cols = c; rows = r;
        Target = new WaveField(cols, rows, 16f, 9f, new FieldSettings());
        tex = new Texture2D(cols, rows, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;
        pixels = new Color32[cols * rows];
        // FullRect: la textura cambia cada cuadro, así que la malla no se recorta según la transparencia
        var sprite = Sprite.Create(tex, new Rect(0, 0, cols, rows), new Vector2(0.5f, 0.5f), cols / 16f, 0, SpriteMeshType.FullRect);
        SpriteFactory.Setup(GetComponent<SpriteRenderer>(), sprite, -90, Color.white);
    }

    void OnDestroy() { if (tex != null) Destroy(tex); }

    static float Smooth(float a, float b, float x)
    {
        float t = Mathf.Clamp01((x - a) / (b - a));
        return t * t * (3f - 2f * t);
    }

    public void Redraw(double time)
    {
        Target.Evaluate(time);
        float[] e = Target.Envelope;
        float th = Target.Settings.EdgeMax;
        // Para que no se vea en escalones: se calcula qué tan lejos (en celdas) está cada celda de la orilla
        // del silencio, usando la pendiente del campo. La línea se dibuja con borde suave y grosor parejo,
        // y el relleno se desvanece en la orilla. El filtro bilineal termina de alisarla.
        for (int j = 0; j < rows; j++)
        {
            int jm = j > 0 ? j - 1 : j, jp = j < rows - 1 ? j + 1 : j;
            for (int i = 0; i < cols; i++)
            {
                int n = j * cols + i;
                int im = i > 0 ? i - 1 : i, ip = i < cols - 1 ? i + 1 : i;
                float gx = (e[j * cols + ip] - e[j * cols + im]) / Mathf.Max(1, ip - im);
                float gy = (e[jp * cols + i] - e[jm * cols + i]) / Mathf.Max(1, jp - jm);
                float g = Mathf.Sqrt(gx * gx + gy * gy) + 0.0001f;
                float dist = (e[n] - th) / g;              // negativo adentro del silencio, en celdas
                float line = 1f - Smooth(0.55f, 1.5f, Mathf.Abs(dist));
                float fill = Mathf.Clamp01(0.5f - dist);   // 1 adentro, 0 afuera, suave en la orilla
                float a = Mathf.Max(line * Line.a, fill * Fill.a);
                if (a < 1f) { pixels[n] = Clear; continue; }
                pixels[n] = new Color32(Line.r, Line.g, Line.b, (byte)a);
            }
        }
        tex.SetPixels32(pixels);
        tex.Apply(false);
    }
}
