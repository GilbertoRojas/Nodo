using UnityEngine;

// La cámara. Hace que el cuarto quepa en cualquier pantalla, sigue a Sil en los niveles anchos y tiembla con los golpes.
public class CameraRig : MonoBehaviour
{
    public float Width = 16f, Height = 9f;
    public float MarginTop = 0.95f, MarginBottom = 0.35f, MarginSide = 0.35f;
    public static bool Shakes = true;

    Camera cam;
    Transform target;
    float zoom = 1f, zoomTarget = 1f;
    float shake, x, look;

    void Awake() { cam = GetComponent<Camera>(); }

    // follow: a quién seguir si el cuarto es más ancho que la pantalla.
    public void Fit(float width, Transform follow, float top = 0.95f, float bottom = 0.35f)
    {
        Width = width;
        target = follow;
        MarginTop = top;
        MarginBottom = bottom;
        shake = 0f; look = 0f;
        zoom = zoomTarget = 1f;
        x = Clamp(follow != null ? follow.position.x : 0f);
        Apply();
    }

    public void Shake(float power) { if (Shakes) shake = Mathf.Max(shake, power); }

    // Acercamiento corto, para dar entrada a un nivel.
    public void Punch(float from) { zoom = from; zoomTarget = 1f; }

    float ViewHeight { get { return Height + MarginTop + MarginBottom; } }
    float Aspect { get { return Mathf.Max(0.5f, cam.aspect); } }

    float SizeFor()
    {
        float byHeight = ViewHeight * 0.5f;
        float wide = Mathf.Min(Width, 16f) + MarginSide * 2f;
        return Mathf.Max(byHeight, wide * 0.5f / Aspect);
    }

    float Clamp(float v)
    {
        float half = SizeFor() * Aspect, limit = Width * 0.5f + MarginSide - half;
        return limit <= 0f ? 0f : Mathf.Clamp(v, -limit, limit);
    }

    void LateUpdate() { Apply(); }

    void Apply()
    {
        if (cam == null) cam = GetComponent<Camera>();
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        zoom = Mathf.Lerp(zoom, zoomTarget, 1f - Mathf.Exp(-dt * 5f));
        shake = Mathf.MoveTowards(shake, 0f, dt * 1.6f);
        if (target != null && Width > 16.5f)
        {
            look = Mathf.Lerp(look, 2.2f, 1f - Mathf.Exp(-dt * 1.5f));
            x = Mathf.Lerp(x, Clamp(target.position.x + look), 1f - Mathf.Exp(-dt * 4.5f));
        }
        else x = Clamp(0f);
        float size = SizeFor() * zoom;
        cam.orthographicSize = size;
        float s = shake * shake * 0.35f, t = Time.unscaledTime * 31f;
        float dx = (Mathf.PerlinNoise(t, 0.3f) - 0.5f) * 2f * s, dy = (Mathf.PerlinNoise(0.7f, t) - 0.5f) * 2f * s;
        cam.transform.position = new Vector3(x + dx, (MarginTop - MarginBottom) * 0.5f + dy, -10f);
    }
}
