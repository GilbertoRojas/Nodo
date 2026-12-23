using UnityEngine;
using UnityEngine.EventSystems;

// Una sola clase lee el puntero, sea ratón o dedo.
// En el celular se usa el primer dedo que toque la mitad derecha de la pantalla,
// porque la mitad izquierda queda libre para el joystick de Sil.
// Excepción: si el dedo cae encima de una bocina (Claims), se toma aunque sea del lado izquierdo.
// Si el joystick no está activo (modos de reto), cualquier dedo sirve.
public static class PointerService
{
    public struct Pointer
    {
        public bool Down;
        public bool Held;
        public bool Up;
        public Vector2 Screen;
        public bool StartedOverUI;
    }

    static int fingerId = -1;
    static bool startedOverUI;
    public static bool RightHalfOnly = true;

    // Lo asigna el nivel: dice si un punto de la pantalla cae sobre una bocina que se puede tocar.
    public static System.Func<Vector2, bool> Claims;

    public static bool IsClaimed(Vector2 screen)
    {
        return Claims != null && Claims(screen);
    }

    public static int FingerId { get { return fingerId; } }

    public static void Reset() { fingerId = -1; startedOverUI = false; Claims = null; }

    public static Pointer Read()
    {
        var p = new Pointer();
        if (Input.touchCount > 0)
        {
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch t = Input.GetTouch(i);
                bool allowed = !RightHalfOnly || t.position.x >= UnityEngine.Screen.width * 0.5f
                               || (t.phase == TouchPhase.Began && IsClaimed(t.position));
                if (t.phase == TouchPhase.Began && allowed && fingerId == -1)
                {
                    fingerId = t.fingerId;
                    startedOverUI = OverUI(t.fingerId);
                    p.Down = true;
                }
                if (t.fingerId != fingerId) continue;
                p.Screen = t.position;
                p.Held = true;
                if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
                {
                    p.Up = true;
                    p.Held = false;
                    fingerId = -1;
                }
            }
            p.StartedOverUI = startedOverUI;
            return p;
        }
        if (fingerId != -1) { p.Up = true; fingerId = -1; }
        p.Screen = Input.mousePosition;
        p.Down = Input.GetMouseButtonDown(0);
        p.Held = Input.GetMouseButton(0);
        p.Up = Input.GetMouseButtonUp(0);
        if (p.Down) startedOverUI = OverUI(-1);
        p.StartedOverUI = startedOverUI;
        return p;
    }

    // Verdadero si el puntero está encima de un botón de la interfaz.
    static bool OverUI(int id)
    {
        if (EventSystem.current == null) return false;
        return id >= 0 ? EventSystem.current.IsPointerOverGameObject(id)
                       : EventSystem.current.IsPointerOverGameObject();
    }
}
