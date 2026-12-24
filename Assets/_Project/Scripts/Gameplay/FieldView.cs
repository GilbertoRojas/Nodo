using UnityEngine;
using Nodo.Core;

// El campo de sonido. Guarda la lógica (WaveField, la que preguntan Sil y los ecos) y le pasa los mismos datos
// al shader, que lo dibuja por pixel en toda la pantalla.
public class FieldView : MonoBehaviour
{
    public WaveField Field { get; private set; }
    public FieldTheme Theme { get; private set; }
    public float Visibility = 1f;               // 0 = apagado (A ciegas y A oscuras)
    public static bool Effects = true;          // brillos del canal, se apagan con "Menos efectos"

    static readonly int EmId = Shader.PropertyToID("_Em"), FaId = Shader.PropertyToID("_Fa"), NId = Shader.PropertyToID("_N"),
        GainId = Shader.PropertyToID("_Gain"), TId = Shader.PropertyToID("_T"), VisId = Shader.PropertyToID("_Vis"), FxId = Shader.PropertyToID("_Fx"),
        RoomId = Shader.PropertyToID("_Cuarto"), ThId = Shader.PropertyToID("_Umbral"), SonarId = Shader.PropertyToID("_Sonar"),
        WaveId = Shader.PropertyToID("_Ola"), HitId = Shader.PropertyToID("_Golpe"), InId = Shader.PropertyToID("_Entrada");

    readonly Vector4[] em = new Vector4[WaveField.MaxEmitters];
    readonly Vector4[] fa = new Vector4[WaveField.MaxEmitters];
    Material mat;
    Transform quad;
    Camera cam;
    Vector4 sonar, front, hit, reveal;
    float hitTime = 99f, hitPower, revealSpeed;
    float ambient;
    float outside = 1f;

    public static FieldView Create(Transform parent, Camera cam, int theme, float width = 16f)
    {
        var go = new GameObject("Campo");
        go.transform.SetParent(parent, false);
        var f = go.AddComponent<FieldView>();
        f.cam = cam;
        f.mat = Res.Material("NodoCampo");
        f.quad = QuadFor(go.transform, f.mat, -100);
        f.SetRoom(width);
        f.SetTheme(theme);
        return f;
    }

    static Mesh square;

    // Un cuadrado de 1 x 1 con el material dado. Lo usan también el contorno y las crestas.
    public static Transform QuadFor(Transform parent, Material m, int order)
    {
        var go = new GameObject("Lienzo");
        go.transform.SetParent(parent, false);
        if (square == null)
        {
            square = new Mesh { name = "Lienzo" };
            square.vertices = new[] { new Vector3(-0.5f, -0.5f), new Vector3(0.5f, -0.5f), new Vector3(0.5f, 0.5f), new Vector3(-0.5f, 0.5f) };
            square.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            square.bounds = new Bounds(Vector3.zero, new Vector3(100f, 100f, 10f));
        }
        go.AddComponent<MeshFilter>().sharedMesh = square;
        var r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = m;
        r.sortingOrder = order;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        return go.transform;
    }

    public static void Cover(Transform quad, Camera cam)
    {
        float h = cam.orthographicSize * 2f + 0.5f, w = h * Mathf.Max(0.5f, cam.aspect) + 0.5f;
        Vector3 c = cam.transform.position;
        quad.position = new Vector3(c.x, c.y, 0f);
        quad.localScale = new Vector3(w, h, 1f);
    }

    public void SetRoom(float width)
    {
        int cols = Mathf.RoundToInt(width * 6f);
        Field = new WaveField(cols, 54, width, LevelDef.Height, new FieldSettings());
        if (mat != null) mat.SetVector(RoomId, new Vector4(width * 0.5f, LevelDef.Height * 0.5f, 0.35f, outside));
    }

    // Cuánto se ve el campo afuera del cuarto. En el menú se sube para que llene toda la pantalla.
    public void SetOutside(float v)
    {
        outside = v;
        mat.SetVector(RoomId, new Vector4(Field.WorldWidth * 0.5f, Field.WorldHeight * 0.5f, 0.35f, v));
    }

    // Quita el marco: el campo llena toda la pantalla (menú y fondos).
    public void SetFrameless() { mat.SetVector(RoomId, new Vector4(200f, 200f, 0.1f, 1f)); }

    public void SetTheme(int i)
    {
        Theme = FieldTheme.Get(i);
        Color[] c = { Theme.Core, Theme.Node, Theme.Deep, Theme.Edge, Theme.Dark, Theme.Mid, Theme.Hot, Theme.Crest, Theme.Line };
        for (int k = 0; k < c.Length; k++) mat.SetVector("_C" + k, c[k]); // en sRGB, el shader convierte al final
    }

    public void SetSonar(Vector2 p, float radius, float strength) { sonar = new Vector4(p.x, p.y, radius, strength); }
    public void SetFront(float x, bool on) { front = new Vector4(x, on ? 1f : 0f, 0f, 0f); }

    // Una sacudida en forma de anillo que sale de un punto.
    public void Hit(Vector2 p, float power) { hit = new Vector4(p.x, p.y, 0f, 0f); hitTime = 0f; hitPower = power; }

    // Al empezar un nivel el campo se destapa en círculo desde Sil.
    public void Reveal(Vector2 p, float speed) { reveal = new Vector4(p.x, p.y, 0.2f, 1f); revealSpeed = speed; }
    public void SkipReveal() { reveal.w = 0f; }

    // needGrid: solo hace falta calcular la rejilla si alguien la usa (los ecos, el conteo de silencio, los retos).
    public void Redraw(double time, bool needGrid)
    {
        if (needGrid) Field.Evaluate(time);
        float dt = Time.unscaledDeltaTime;
        ambient = (ambient + dt) % 600f;
        if (hitTime < 2f) { hitTime += dt; hit.z = hitTime * 9f; hit.w = hitPower * Mathf.Clamp01(1f - hitTime / 1.1f); }
        if (reveal.w > 0.5f) { reveal.z += dt * revealSpeed; if (reveal.z > 48f) reveal.w = 0f; }

        Pack(Field, time, em, fa);
        mat.SetVectorArray(EmId, em);
        mat.SetVectorArray(FaId, fa);
        mat.SetFloat(NId, Field.EmitterCount);
        mat.SetFloat(GainId, Field.Gain);
        mat.SetFloat(TId, ambient);
        mat.SetFloat(VisId, Visibility);
        mat.SetFloat(FxId, Effects ? 1f : 0f);
        mat.SetVector(ThId, new Vector4(Field.Settings.NodeMax, Field.Settings.EdgeMax, 0f, 0f));
        mat.SetVector(SonarId, sonar);
        mat.SetVector(WaveId, front);
        mat.SetVector(HitId, hit);
        mat.SetVector(InId, reveal);
        Cover(quad, cam);
    }

    // Pone los emisores en el formato que lee el shader: posición, número de onda, volumen y fase de este instante.
    public static void Pack(WaveField f, double time, Vector4[] em, Vector4[] fa)
    {
        float inv = f.InvNorm;
        for (int i = 0; i < em.Length; i++)
        {
            if (i >= f.EmitterCount) { em[i] = new Vector4(0f, 0f, 1f, 0f); fa[i] = Vector4.zero; continue; }
            EmitterState e = f.EmitterAt(i);
            int h = Mathf.Max(1, e.Harmonic);
            double w = 2.0 * System.Math.PI * f.Settings.BeatHz * h * time;
            em[i] = new Vector4(e.X, e.Y, 2f * Mathf.PI * h / f.Settings.BaseWavelength, e.Amplitude * inv);
            fa[i] = new Vector4((float)(w % (2.0 * System.Math.PI)) + e.PhaseStep * Mathf.PI / 4f, 0f, 0f, 0f);
        }
    }

    void OnDestroy() { if (mat != null) Destroy(mat); }
}
