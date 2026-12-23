using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Joystick flotante: aparece donde se pone el pulgar, en la mitad izquierda de la pantalla.
// Ignora los toques que empiezan a menos de 44 píxeles de un borde, para no pelear con los gestos
// del sistema, y los que empiezan encima de un botón.
public class FloatingJoystick : MonoBehaviour
{
    public Vector2 Value { get; private set; }

    float radiusPixels = 120f;
    int finger = -1;
    Vector2 origin;
    RectTransform canvasRect;
    RectTransform baseImg;
    RectTransform knobImg;
    const float EdgeDeadZone = 44f;

    public static FloatingJoystick Create(RectTransform canvas)
    {
        var go = new GameObject("Joystick", typeof(RectTransform));
        go.transform.SetParent(canvas, false);
        var full = (RectTransform)go.transform;
        full.anchorMin = Vector2.zero;
        full.anchorMax = Vector2.one;
        full.offsetMin = full.offsetMax = Vector2.zero;
        var j = go.AddComponent<FloatingJoystick>();
        j.canvasRect = canvas;
        j.baseImg = MakeImage(go.transform, "Base", Res.Sprite("UI/ui_joystick_base"), 240f);
        j.knobImg = MakeImage(go.transform, "Perilla", Res.Sprite("UI/ui_joystick_perilla"), 110f);
        j.baseImg.gameObject.SetActive(false);
        j.knobImg.gameObject.SetActive(false);
        return j;
    }

    static RectTransform MakeImage(Transform parent, string name, Sprite s, float size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var img = go.AddComponent<Image>();
        img.sprite = s;
        img.raycastTarget = false;
        img.color = new Color(1f, 1f, 1f, 0.55f);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = Vector2.zero;
        rt.sizeDelta = new Vector2(size, size);
        return rt;
    }

    void OnEnable() { MoveInput.Joystick = this; }
    void OnDisable() { if (MoveInput.Joystick == this) MoveInput.Joystick = null; Value = Vector2.zero; finger = -1; Show(false); }

    void Awake()
    {
        if (Screen.dpi > 0f) radiusPixels = Mathf.Max(80f, Screen.dpi * 0.35f);
    }

    void Update()
    {
        Value = Vector2.zero;
        bool held = false;
        // si Android no avisó que se soltó el dedo (por ejemplo al salir de la app), se suelta aquí
        if (Input.touchCount == 0) finger = -1;
        for (int i = 0; i < Input.touchCount; i++)
        {
            Touch t = Input.GetTouch(i);
            // si el dedo cae sobre una bocina, ese toque es para la bocina y no para el joystick
            if (t.phase == TouchPhase.Began && finger == -1 && t.position.x < Screen.width * 0.5f && !NearEdge(t.position)
                && t.fingerId != PointerService.FingerId && !PointerService.IsClaimed(t.position))
            {
                bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(t.fingerId);
                if (!overUI)
                {
                    finger = t.fingerId;
                    origin = t.position;
                }
            }
            if (t.fingerId != finger) continue;
            if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
            {
                finger = -1;
                continue;
            }
            held = true;
            Value = Vector2.ClampMagnitude((t.position - origin) / radiusPixels, 1f);
            Place(origin, origin + Value * radiusPixels);
        }
        Show(held);
    }

    bool NearEdge(Vector2 p)
    {
        return p.x < EdgeDeadZone || p.y < EdgeDeadZone || p.x > Screen.width - EdgeDeadZone || p.y > Screen.height - EdgeDeadZone;
    }

    void Show(bool on)
    {
        if (baseImg != null && baseImg.gameObject.activeSelf != on) baseImg.gameObject.SetActive(on);
        if (knobImg != null && knobImg.gameObject.activeSelf != on) knobImg.gameObject.SetActive(on);
    }

    void Place(Vector2 baseScreen, Vector2 knobScreen)
    {
        if (canvasRect == null) return;
        Vector2 a, b;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, baseScreen, null, out a);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, knobScreen, null, out b);
        // los anclajes están en la esquina inferior izquierda, se pasa de centro a esquina
        Vector2 offset = canvasRect.rect.size * 0.5f;
        baseImg.anchoredPosition = a + offset;
        knobImg.anchoredPosition = b + offset;
    }
}
