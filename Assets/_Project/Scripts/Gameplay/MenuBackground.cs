using UnityEngine;
using Nodo.Core;

// Menú vivo: detrás de los botones se mueven franjas que nunca se repiten.
// Tres bocinas invisibles dan vueltas despacio con velocidades que no coinciden.
public class MenuBackground : MonoBehaviour
{
    FieldRenderer field;
    double t;

    public static MenuBackground Create(Transform parent)
    {
        var go = new GameObject("Menu vivo");
        go.transform.SetParent(parent, false);
        go.AddComponent<SpriteRenderer>();
        var mb = go.AddComponent<MenuBackground>();
        mb.field = go.AddComponent<FieldRenderer>();
        mb.field.Dim = 0.38f;
        mb.field.Resize(192, 108); // sus bocinas siempre se mueven, con esta rejilla basta
        return mb;
    }

    void Update()
    {
        t += Time.deltaTime;
        float a = (float)t;
        WaveField f = field.Field;
        f.SetEmitter(0, new EmitterState(Mathf.Sin(a * 0.071f) * 6f, Mathf.Cos(a * 0.053f) * 3.5f, 2, 0));
        f.SetEmitter(1, new EmitterState(Mathf.Cos(a * 0.047f + 1f) * 7f, Mathf.Sin(a * 0.089f + 2f) * 3f, 2, 3));
        f.SetEmitter(2, new EmitterState(Mathf.Sin(a * 0.031f + 4f) * 5f, Mathf.Sin(a * 0.067f) * 4f, 3, 5, 0.6f));
        f.SetEmitterCount(3);
        field.Redraw(t * 0.6);
    }
}
