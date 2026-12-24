using System;
using UnityEngine;

// Animaciones chiquitas para la interfaz: corre una función cada cuadro durante un tiempo.
// Usa tiempo sin escala para que funcione con el juego en pausa.
public class UiTween : MonoBehaviour
{
    Action<float> step;
    Action done;
    float duration;
    float delay;
    float t;

    public static UiTween Run(GameObject host, float duration, Action<float> step, Action done = null, float delay = 0f)
    {
        var tw = host.AddComponent<UiTween>();
        tw.duration = Mathf.Max(0.0001f, duration);
        tw.step = step;
        tw.done = done;
        tw.delay = delay;
        if (step != null) step(0f);
        return tw;
    }

    void Update()
    {
        if (delay > 0f) { delay -= Time.unscaledDeltaTime; return; }
        t += Time.unscaledDeltaTime;
        float k = Mathf.Clamp01(t / duration);
        if (step != null) step(k);
        if (k >= 1f)
        {
            if (done != null) done();
            Destroy(this);
        }
    }

    // Curva con rebote, para que los sellos "caigan".
    public static float Back(float k)
    {
        const float s = 1.70158f;
        k -= 1f;
        return k * k * ((s + 1f) * k + s) + 1f;
    }

    public static float Smooth(float k) { return k * k * (3f - 2f * k); }
}
