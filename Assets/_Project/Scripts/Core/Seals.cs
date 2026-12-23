namespace Nodo.Core
{
    // Los tres sellos de cada nivel. Se guardan como bits en un entero.
    public static class Seals
    {
        public const int Crossed = 1;   // Cruzaste: terminaste el nivel
        public const int Clean = 2;     // Sin ruido: no reiniciaste ni una vez
        public const int Master = 4;    // Plan maestro: ajustes de la meta o menos, o tiempo meta

        public static readonly string[] Names = { "Cruzaste", "Sin ruido", "Plan maestro" };

        public static int Compute(int restarts, int adjustments, int parAdjustments, float time, float parTime)
        {
            int s = Crossed;
            if (restarts == 0) s |= Clean;
            bool master = parAdjustments >= 0 ? adjustments <= parAdjustments : time <= parTime;
            if (master) s |= Master;
            return s;
        }

        public static int Count(int mask)
        {
            int n = 0;
            for (int i = 0; i < 3; i++) if ((mask & (1 << i)) != 0) n++;
            return n;
        }

        public static bool Has(int mask, int index) { return (mask & (1 << index)) != 0; }
    }
}
