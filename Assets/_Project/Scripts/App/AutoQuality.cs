using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Cuida los cuadros por segundo en celulares sencillos: si el juego no alcanza, baja un poco la resolución
// del campo. La interfaz y los textos no cambian. En la computadora no hace nada.
public class AutoQuality : MonoBehaviour
{
    static readonly float[] Steps = { 1f, 0.85f, 0.72f, 0.6f };
    const float Slow = 1f / 48f, Window = 2.5f;

    UniversalRenderPipelineAsset asset;
    float start = 1f, sum, rest = 2.5f, before;
    int step, frames;

    void Start()
    {
        asset = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if (!Application.isMobilePlatform || asset == null) { enabled = false; return; }
        // en pantallas 2K no hace falta calcular cada punto
        start = Mathf.Min(1f, 1200f / Mathf.Max(1, Mathf.Min(Screen.width, Screen.height)));
        Apply();
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        if (dt > 0.25f) return; // un tirón de carga no cuenta
        rest -= dt;
        if (rest > 0f) return;
        sum += dt;
        frames++;
        if (sum < Window) return;
        float average = sum / frames;
        sum = 0f; frames = 0;
        if (before > 0f && average > before * 0.93f)
        {
            // bajar no ayudó (por ejemplo, el ahorro de batería limita a 30): se regresa y ya no se mueve
            step--;
            Apply();
            enabled = false;
            return;
        }
        before = 0f;
        if (average <= Slow || step >= Steps.Length - 1) return;
        before = average;
        step++;
        Apply();
        rest = 0.8f;
    }

    void Apply() { asset.renderScale = start * Steps[step]; }
}
