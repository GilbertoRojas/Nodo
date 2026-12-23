using UnityEngine;

// Lee el movimiento de Sil: teclado (WASD o flechas) o el joystick del celular.
public static class MoveInput
{
    public static FloatingJoystick Joystick; // lo asigna el joystick al iniciar

    public static Vector2 Read()
    {
        Vector2 v = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
        if (Joystick != null && Joystick.isActiveAndEnabled && Joystick.Value.sqrMagnitude > 0.0001f)
            v = Joystick.Value;
        return v;
    }
}
