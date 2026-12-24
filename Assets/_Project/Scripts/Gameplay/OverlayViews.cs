using UnityEngine;
using Nodo.Core;

// El patrón objetivo de Copia la onda: se dibuja encima del campo como un contorno.
public class TargetView : MonoBehaviour
{
    public WaveField Target { get; private set; }
    readonly Vector4[] em = new Vector4[WaveField.MaxEmitters], fa = new Vector4[WaveField.MaxEmitters];
    Material mat;
    Transform quad;
    Camera cam;
    public float Alpha = 1f;

    public static TargetView Create(Transform parent, Camera cam, WaveField like, Color color)
    {
        var go = new GameObject("Contorno");
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<TargetView>();
        t.cam = cam;
        t.Target = new WaveField(like.Cols, like.Rows, like.WorldWidth, like.WorldHeight, new FieldSettings());
        t.mat = Res.Material("NodoContorno");
        t.mat.SetVector("_Color", color);
        t.mat.SetVector("_Cuarto", new Vector4(like.WorldWidth * 0.5f, like.WorldHeight * 0.5f, 0f, 0f));
        t.mat.SetVector("_Umbral", new Vector4(like.Settings.NodeMax, like.Settings.EdgeMax, 0f, 0f));
        t.quad = FieldView.QuadFor(go.transform, t.mat, -90);
        return t;
    }

    public void Redraw(double time)
    {
        Target.Evaluate(time);
        FieldView.Pack(Target, time, em, fa);
        mat.SetVectorArray("_Em", em);
        mat.SetVectorArray("_Fa", fa);
        mat.SetFloat("_N", Target.EmitterCount);
        mat.SetFloat("_T", Time.unscaledTime % 600f);
        mat.SetFloat("_Alfa", Alpha);
        FieldView.Cover(quad, cam);
    }

    void OnDestroy() { if (mat != null) Destroy(mat); }
}

// Las crestas y los valles de cada bocina, para Adivina el silencio.
public class CrestView : MonoBehaviour
{
    readonly Vector4[] em = new Vector4[WaveField.MaxEmitters], fa = new Vector4[WaveField.MaxEmitters], tone = new Vector4[WaveField.MaxEmitters];
    Material mat;
    Transform quad;
    Camera cam;
    public float Alpha = 1f;

    public static CrestView Create(Transform parent, Camera cam, Color[] colors)
    {
        var go = new GameObject("Crestas");
        go.transform.SetParent(parent, false);
        var c = go.AddComponent<CrestView>();
        c.cam = cam;
        c.mat = Res.Material("NodoCrestas");
        for (int i = 0; i < colors.Length; i++) c.tone[i] = colors[i];
        c.mat.SetVectorArray("_Tono", c.tone);
        c.mat.SetVector("_Cuarto", new Vector4(8f, 4.5f, 0f, 0f));
        c.quad = FieldView.QuadFor(go.transform, c.mat, -80);
        return c;
    }

    public void Redraw(WaveField f, double time)
    {
        FieldView.Pack(f, time, em, fa);
        mat.SetVectorArray("_Em", em);
        mat.SetVectorArray("_Fa", fa);
        mat.SetFloat("_N", f.EmitterCount);
        mat.SetFloat("_Alfa", Alpha);
        FieldView.Cover(quad, cam);
    }

    void OnDestroy() { if (mat != null) Destroy(mat); }
}
