using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Joystick flotante: aparece donde se pone el pulgar, en su mitad de la pantalla.
// Si el pulgar se aleja mucho, la base lo sigue, para que nunca haya que levantar el dedo.
// Ignora los toques pegados a la orilla, para no pelear con los gestos del sistema.
public class FloatingJoystick : MonoBehaviour
{
    public Vector2 Value { get; private set; }

    const float EdgeDeadZone = 26f, DeadZone = 0.10f;
    float radius = 120f;
    int finger = -1;
    Vector2 origin, knobAt;
    RectTransform rect, baseImg, knobImg;
    CanvasGroup group;
    float alpha;

    public static FloatingJoystick Create(RectTransform parent)
    {
        RectTransform root = UIKit.Stretch(UIKit.Node(parent, "Joystick"));
        var j = root.gameObject.AddComponent<FloatingJoystick>();
        j.rect = root;
        j.group = UIKit.Group(root.gameObject);
        j.group.blocksRaycasts = false;
        j.baseImg = Make(root, "Base", "UI/joystick_base", 270f, 0.75f);
        j.knobImg = Make(root, "Perilla", "UI/joystick_perilla", 118f, 0.95f);
        j.group.alpha = 0f;
        return j;
    }

    static RectTransform Make(Transform parent, string name, string sprite, float size, float a)
    {
        Image img = UIKit.Image(parent, name, Res.Sprite(sprite), new Color(1f, 1f, 1f, a));
        return UIKit.Place(img.rectTransform, Vector2.zero, Vector2.zero, new Vector2(size, size));
    }

    void OnEnable() { MoveInput.Joystick = this; }
    void OnDisable() { if (MoveInput.Joystick == this) MoveInput.Joystick = null; Value = Vector2.zero; finger = -1; }
    void Awake() { if (Screen.dpi > 0f) radius = Mathf.Clamp(Screen.dpi * 0.33f, 70f, Screen.height * 0.16f); }

    void Update()
    {
        Value = Vector2.zero;
        // si Android no avisó que se soltó el dedo (por ejemplo al salir de la app), se suelta aquí
        if (Input.touchCount == 0) finger = -1;
        bool held = false;
        for (int i = 0; i < Input.touchCount; i++)
        {
            Touch t = Input.GetTouch(i);
            if (t.phase == TouchPhase.Began && finger == -1 && MoveInput.OnJoystickSide(t.position) && !NearEdge(t.position)
                && t.fingerId != PointerService.FingerId && !PointerService.IsClaimed(t.position))
            {
                bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(t.fingerId);
                if (!overUI) { finger = t.fingerId; origin = t.position; }
            }
            if (t.fingerId != finger) continue;
            if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) { finger = -1; continue; }
            held = true;
            Vector2 d = t.position - origin;
            if (d.magnitude > radius * 1.25f) origin = t.position - d.normalized * radius * 1.25f;
            Vector2 v = Vector2.ClampMagnitude((t.position - origin) / radius, 1f);
            Value = v.magnitude < DeadZone ? Vector2.zero : v;
            knobAt = origin + v * radius;
        }
        if (held) Place(origin, knobAt);
        alpha = Mathf.MoveTowards(alpha, held ? 0.85f : 0f, Time.unscaledDeltaTime * 7f);
        group.alpha = alpha;
    }

    static bool NearEdge(Vector2 p) { return p.x < EdgeDeadZone || p.y < EdgeDeadZone || p.x > Screen.width - EdgeDeadZone || p.y > Screen.height - EdgeDeadZone; }

    void Place(Vector2 baseScreen, Vector2 knobScreen)
    {
        Vector2 a, b;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, baseScreen, null, out a);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, knobScreen, null, out b);
        // los anclajes están en la esquina inferior izquierda, se pasa de centro a esquina
        Vector2 offset = new Vector2(rect.rect.width * rect.pivot.x, rect.rect.height * rect.pivot.y);
        baseImg.anchoredPosition = a + offset;
        knobImg.anchoredPosition = b + offset;
        float s = Mathf.Max(1f, radius * 2f / Mathf.Max(1f, 0.93f * 270f * rect.lossyScale.x)); // que el aro mida lo mismo que el alcance del pulgar
        baseImg.localScale = Vector3.one * Mathf.Min(s, 1.6f);
    }
}
