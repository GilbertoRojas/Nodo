using UnityEngine;
using Nodo.Core;

// Dibuja el campo de ondas en una textura que se estira para cubrir los 16 x 9 del mundo.
// Verde claro es silencio, verde oscuro casi silencio y naranja ruido.
// Para que no se vea pixeleado: la rejilla es fina (320 x 180 en PC), los cambios de color entre
// zonas son suaves y la textura se filtra. En el ruido se ven pasar las crestas de la onda,
// así se nota que el sonido se mueve. Las reglas del juego siguen usando los umbrales exactos.
[RequireComponent(typeof(SpriteRenderer))]
public class FieldRenderer : MonoBehaviour
{
    [SerializeField] int cols = 320;
    [SerializeField] int rows = 180;
    [SerializeField] float worldWidth = 16f;
    [SerializeField] float worldHeight = 9f;

    public WaveField Field { get; private set; }

    // 1 normal, 0 oculto (modo A ciegas). Dim oscurece todo, se usa en el menú.
    public float Visibility = 1f;
    public float Dim = 1f;
    // Qué tanto se ven las crestas moviéndose dentro del ruido (0 apagado).
    public float Ripple = 0.22f;

    // 0 normal, 1 para daltonismo (paleta de Okabe e Ito)
    public static int PaletteMode;

    public static readonly Color32 Background = new Color32(17, 19, 24, 255);

    Texture2D tex;
    Color32[] pixels;
    SpriteRenderer sr;
    readonly Color32[] lut = new Color32[256];
    readonly bool[] noisy = new bool[256];
    float lutVis = -1f, lutDim = -1f;
    int lutPalette = -1;

    void Awake()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        cols = 192;
        rows = 108;
#endif
        sr = GetComponent<SpriteRenderer>();
        Build(cols, rows);
        AddVignette();
    }

    // Un velo que oscurece suave las orillas, para que el cuarto no se vea plano.
    static Sprite vignette;

    void AddVignette()
    {
        if (vignette == null)
        {
            const int w = 128, h = 72;
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Bilinear;
            var px = new Color32[w * h];
            for (int j = 0; j < h; j++)
                for (int i = 0; i < w; i++)
                {
                    float x = (i + 0.5f) / w * 2f - 1f, y = (j + 0.5f) / h * 2f - 1f;
                    float d = Mathf.Sqrt(x * x * 0.8f + y * y * 0.9f);
                    float a = Smooth(0.55f, 1.25f, d) * 0.55f;
                    px[j * w + i] = new Color32(8, 9, 12, (byte)(a * 255f));
                }
            t.SetPixels32(px);
            t.Apply();
            vignette = Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), w / worldWidthStatic, 0, SpriteMeshType.FullRect);
        }
        SpriteFactory.Add(transform, "Velo", vignette, -95, Color.white);
    }

    const float worldWidthStatic = 16f;

    // Cambia la resolución de la rejilla (el menú usa una más chica porque sus bocinas siempre se mueven).
    public void Resize(int c, int r)
    {
        if (c == cols && r == rows && Field != null) return;
        if (tex != null) Destroy(tex);
        Build(c, r);
    }

    void Build(int c, int r)
    {
        cols = c;
        rows = r;
        Field = new WaveField(cols, rows, worldWidth, worldHeight, new FieldSettings());
        tex = new Texture2D(cols, rows, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.anisoLevel = 0;
        pixels = new Color32[cols * rows];
        float ppu = cols / worldWidth;
        var sprite = Sprite.Create(tex, new Rect(0, 0, cols, rows), new Vector2(0.5f, 0.5f), ppu, 0, SpriteMeshType.FullRect);
        SpriteFactory.Setup(sr, sprite, -100, Color.white);
        lutVis = -1f;
    }

    void OnDestroy() { if (tex != null) Destroy(tex); }

    public static void Colors(int mode, out Color32 node, out Color32 edge, out Color32 lowNoise, out Color32 highNoise)
    {
        if (mode == 1)
        {
            node = new Color32(86, 180, 233, 255);
            edge = new Color32(30, 70, 110, 255);
            lowNoise = new Color32(150, 120, 20, 255);
            highNoise = new Color32(240, 200, 20, 255);
        }
        else
        {
            node = new Color32(93, 202, 165, 255);
            edge = new Color32(40, 92, 80, 255);
            lowNoise = new Color32(140, 56, 30, 255);
            highNoise = new Color32(226, 100, 56, 255);
        }
    }

    public static Color NodeColor
    {
        get { Color32 a, b, c, d; Colors(PaletteMode, out a, out b, out c, out d); return a; }
    }

    public static Color NoiseColor
    {
        get { Color32 a, b, c, d; Colors(PaletteMode, out a, out b, out c, out d); return d; }
    }

    static float Smooth(float a, float b, float x)
    {
        float t = Mathf.Clamp01((x - a) / (b - a));
        return t * t * (3f - 2f * t);
    }

    // Tabla de 256 colores con transiciones suaves en las orillas de cada zona.
    void BuildLut()
    {
        Color32 node, edge, low, high;
        Colors(PaletteMode, out node, out edge, out low, out high);
        FieldSettings s = Field.Settings;
        Color nodeLight = Color.Lerp(node, new Color32(225, 255, 244, 255), 0.35f);
        const float soft = 0.035f;
        for (int i = 0; i < 256; i++)
        {
            float e = i / 255f;
            // dentro del silencio: más claro al centro
            Color cNode = Color.Lerp(nodeLight, (Color)node, Smooth(0f, s.NodeMax, e));
            Color cNoise = Color.Lerp((Color)low, (Color)high, Smooth(s.EdgeMax, 1f, e));
            float toEdge = Smooth(s.NodeMax - soft, s.NodeMax + soft, e);
            float toNoise = Smooth(s.EdgeMax - soft, s.EdgeMax + soft, e);
            Color c = Color.Lerp(cNode, (Color)edge, toEdge);
            c = Color.Lerp(c, cNoise, toNoise);
            Color shown = Color.Lerp((Color)Background, c, Mathf.Clamp01(Visibility) * Dim);
            shown.a = 1f;
            lut[i] = shown;
            noisy[i] = e > s.EdgeMax;
        }
        lutVis = Visibility; lutDim = Dim; lutPalette = PaletteMode;
    }

    public void Redraw(double time)
    {
        Field.Evaluate(time);
        if (lutVis != Visibility || lutDim != Dim || lutPalette != PaletteMode) BuildLut();
        float[] env = Field.Envelope;
        float[] wave = Field.Wave;
        float ripple = Ripple * Mathf.Clamp01(Visibility);
        for (int n = 0; n < env.Length; n++)
        {
            float e = env[n];
            int k = (int)(e * 255f);
            if (k < 0) k = 0; else if (k > 255) k = 255;
            Color32 c = lut[k];
            if (noisy[k] && ripple > 0f && e > 0.0001f)
            {
                // la cresta de la onda pasa: brilla un poco más, el valle se oscurece un poco
                float f = 1f + ripple * (wave[n] / e) * Mathf.Clamp01((e - 0.45f) * 4f);
                c.r = (byte)Mathf.Min(255f, c.r * f);
                c.g = (byte)Mathf.Min(255f, c.g * f);
                c.b = (byte)Mathf.Min(255f, c.b * f);
            }
            pixels[n] = c;
        }
        tex.SetPixels32(pixels);
        tex.Apply(false);
    }
}
