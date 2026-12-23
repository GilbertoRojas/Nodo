namespace Nodo.Core
{
    // Generador de números con semilla propia (xorshift de 32 bits).
    // Solo usa enteros, así el reto del día sale igual en Windows y en Android.
    public class Prng
    {
        uint s;

        public Prng(int seed)
        {
            s = (uint)seed * 2654435761u ^ 0x9E3779B9u;
            if (s == 0) s = 1;
            for (int i = 0; i < 4; i++) Next();
        }

        public uint Next()
        {
            s ^= s << 13;
            s ^= s >> 17;
            s ^= s << 5;
            return s;
        }

        // entero entre min (incluido) y max (excluido)
        public int Range(int min, int max)
        {
            if (max <= min) return min;
            return min + (int)(Next() % (uint)(max - min));
        }

        // número entre 0 y 1 con pasos de 1/1000, sin depender de la precisión de cada plataforma
        public float Value() { return Range(0, 1001) / 1000f; }

        public float Range(float min, float max) { return min + (max - min) * Value(); }
    }
}
