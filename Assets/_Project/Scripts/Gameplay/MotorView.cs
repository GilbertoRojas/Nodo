using UnityEngine;
using Nodo.Core;

// El motor del nivel 8. Tiembla mientras ruge y se calma cuando la sala queda en silencio.
public class MotorView : MonoBehaviour
{
    SpriteRenderer sr;
    float t;
    public float Calm; // 0 ruge, 1 callado

    public static MotorView Create(Transform parent, float x, float y)
    {
        var go = new GameObject("Motor");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(x, y, 0f);
        var v = go.AddComponent<MotorView>();
        v.sr = SpriteFactory.Add(go.transform, "Imagen", Res.Sprite("spr_motor"), 2, Color.white);
        return v;
    }

    void Update()
    {
        t += Time.deltaTime;
        float shake = (1f - Calm) * 0.04f;
        sr.transform.localPosition = new Vector3(Mathf.Sin(t * 37f) * shake, Mathf.Cos(t * 29f) * shake, 0f);
        sr.color = Color.Lerp(Color.white, new Color(0.55f, 0.6f, 0.62f, 1f), Calm);
    }
}

