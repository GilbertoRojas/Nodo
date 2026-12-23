using UnityEngine;
using UnityEngine.UI;

// Gráfica de radar de seis puntas para Tu mente en Nodo. Cada punta es una habilidad,
// de 0 (centro) a 1 (orilla). Dibuja un abanico de triángulos desde el centro.
public class RadarGraphic : MaskableGraphic
{
    float[] values = new float[6];
    float[] shown = new float[6];

    public void SetValues(float[] v)
    {
        values = (float[])v.Clone();
        SetVerticesDirty();
    }

    void Update()
    {
        bool changed = false;
        for (int i = 0; i < shown.Length; i++)
        {
            float target = i < values.Length ? values[i] : 0f;
            float next = Mathf.MoveTowards(shown[i], target, Time.unscaledDeltaTime * 1.5f);
            if (next != shown[i]) { shown[i] = next; changed = true; }
        }
        if (changed) SetVerticesDirty();
    }

    public static Vector2 Corner(int i, float radius)
    {
        float a = (90f - i * 60f) * Mathf.Deg2Rad;
        return new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius;
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        Rect r = rectTransform.rect;
        float radius = Mathf.Min(r.width, r.height) * 0.5f * 0.8f;
        Vector2 c = r.center;
        UIVertex v = UIVertex.simpleVert;
        v.color = color;
        v.position = c;
        vh.AddVert(v);
        for (int i = 0; i < 6; i++)
        {
            float k = Mathf.Max(0.04f, shown[i]);
            v.position = c + Corner(i, radius * k);
            vh.AddVert(v);
        }
        for (int i = 0; i < 6; i++) vh.AddTriangle(0, 1 + i, 1 + (i + 1) % 6);
    }
}
