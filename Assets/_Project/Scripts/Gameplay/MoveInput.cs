using UnityEngine;

// Lee el movimiento de Sil: teclado (WASD o flechas), control, o el joystick del celular.
public static class MoveInput
{
    public static FloatingJoystick Joystick; // lo asigna el joystick al iniciar
    public static bool JoystickOnRight;      // opción para zurdos

    // Un piloto automático para las pruebas dentro del editor. En el juego normal siempre es null.
    public static System.Func<Vector2> Autopilot;

    public static Vector2 Read()
    {
        if (Autopilot != null) return Autopilot();
        Vector2 v = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
        if (Joystick != null && Joystick.isActiveAndEnabled && Joystick.Value.sqrMagnitude > 0.0001f) v = Joystick.Value;
        return Vector2.ClampMagnitude(v, 1f);
    }

    // ¿Ese punto de la pantalla cae en la mitad del joystick?
    public static bool OnJoystickSide(Vector2 screen)
    {
        bool right = screen.x >= Screen.width * 0.5f;
        return right == JoystickOnRight;
    }
}
