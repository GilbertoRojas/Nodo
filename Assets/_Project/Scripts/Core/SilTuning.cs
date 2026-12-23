namespace Nodo.Core
{
    // Los números de sensación de Sil, en un solo lugar para que el juego y el solver usen los mismos.
    // Ajustados después de la guía: con los valores originales se podía cruzar casi cualquier franja
    // naranja corriendo, y los niveles dejaban de ser rompecabezas.
    public static class SilTuning
    {
        public const float MaxSpeed = 3.2f;
        public const float SpeedInNode = 1f;
        public const float SpeedInEdge = 0.45f;
        public const float SpeedInAntinode = 0.6f;
        public const float RecoverInNode = 0.6f;   // por segundo
        public const float RecoverInEdge = 0.15f;
        public const float DamageMin = 0.8f;       // por segundo al entrar al naranja
        public const float DamageMax = 2.0f;       // por segundo con ruido total
        public const float Radius = 0.25f;
        public const float BodySample = 0.12f;

        public static float Damage(float e, FieldSettings s)
        {
            float t = (e - s.EdgeMax) / (1f - s.EdgeMax);
            if (t < 0f) t = 0f; else if (t > 1f) t = 1f;
            return DamageMin + (DamageMax - DamageMin) * t;
        }
    }
}
