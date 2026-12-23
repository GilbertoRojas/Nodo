namespace Nodo.Core
{
    // Compara las zonas en silencio de dos campos, celda por celda.
    // Regresa la parte que comparten entre la parte que tiene cualquiera de los dos (de 0 a 1).
    public static class PatternMatcher
    {
        public static float Match(float[] a, float[] b, float threshold)
        {
            int both = 0, any = 0;
            for (int i = 0; i < a.Length; i++)
            {
                bool sa = a[i] < threshold, sb = b[i] < threshold;
                if (sa && sb) both++;
                if (sa || sb) any++;
            }
            return any == 0 ? 1f : both / (float)any;
        }
    }
}
