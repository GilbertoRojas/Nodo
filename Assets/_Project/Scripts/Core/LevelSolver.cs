using System;

namespace Nodo.Core
{
    // Juega un nivel "en la cabeza" para saber si se puede ganar con cierta configuración de bocinas.
    // Recorre una rejilla de 0.2 unidades paso a paso en el tiempo y lleva el aguante de Sil,
    // con los mismos números que PlayerController. Sirve para diseñar niveles y para las pruebas.
    // No toma en cuenta a los ecos.
    public static class LevelSolver
    {
        const float Cell = 0.2f;
        const int Cols = 80;
        const int Rows = 45;
        const float SilRadius = SilTuning.Radius;
        const float Body = SilTuning.BodySample;
        const float NodeSpeed = SilTuning.MaxSpeed;
        const int EnduranceMax = 64; // aguante en sesentaicuatroavos

        public static float CellX(int i) { return -8f + (i + 0.5f) * Cell; }
        public static float CellY(int j) { return -4.5f + (j + 0.5f) * Cell; }

        // Regresa el tiempo en segundos en que Sil llega a la salida, o -1 si no se puede.
        public static float Solve(LevelDef lv, EmitterState[] speakers, float horizon = 40f, float damageScale = 1f)
        {
            var settings = new FieldSettings();
            var f = new WaveField(2, 2, 16f, 9f, settings);
            f.SetEmitter(0, lv.MotorState);
            for (int i = 0; i < speakers.Length; i++) f.SetEmitter(i + 1, speakers[i]);
            f.SetEmitterCount(speakers.Length + 1);

            // Periodo del patrón. Si todos los tonos son iguales el patrón está quieto.
            int g = 0;
            int h0 = lv.MotorHarmonic;
            for (int i = 0; i < speakers.Length; i++) g = Gcd(g, Math.Abs(speakers[i].Harmonic - h0));
            int steps = 1;
            float dt = Cell / NodeSpeed;
            if (g > 0)
            {
                float period = 1f / (settings.BeatHz * g);
                steps = Math.Max(1, (int)Math.Round(period / dt));
                dt = period / steps;
            }

            int n = Cols * Rows;
            bool[] blocked = new bool[n];
            for (int j = 0; j < Rows; j++)
                for (int i = 0; i < Cols; i++)
                {
                    float x = CellX(i), y = CellY(j);
                    bool b = x < -8f + SilRadius || x > 8f - SilRadius || y < -4.5f + SilRadius || y > 4.5f - SilRadius;
                    for (int w = 0; w < lv.Walls.Length && !b; w++)
                        if (lv.Walls[w].Distance(x, y) < SilRadius - 0.02f) b = true;
                    blocked[j * Cols + i] = b;
                }

            // valor del campo en el cuerpo de Sil por celda y por paso del ciclo
            float[][] env = new float[steps][];
            for (int s = 0; s < steps; s++)
            {
                double t = s * dt;
                float[] e = new float[n];
                for (int j = 0; j < Rows; j++)
                    for (int i = 0; i < Cols; i++)
                    {
                        int k = j * Cols + i;
                        if (blocked[k]) { e[k] = 1f; continue; }
                        float x = CellX(i), y = CellY(j);
                        float v = f.SampleAt(x, y, t);
                        v = Math.Min(v, f.SampleAt(x + Body, y, t));
                        v = Math.Min(v, f.SampleAt(x - Body, y, t));
                        v = Math.Min(v, f.SampleAt(x, y + Body, t));
                        v = Math.Min(v, f.SampleAt(x, y - Body, t));
                        e[k] = v;
                    }
                env[s] = e;
            }

            int start = Nearest(lv.SpawnX, lv.SpawnY, blocked);
            if (start < 0) return -1f;

            int[] cur = new int[n];
            int[] nxt = new int[n];
            for (int k = 0; k < n; k++) cur[k] = int.MaxValue;
            cur[start] = 0;

            int maxSteps = (int)(horizon / dt);
            for (int step = 0; step < maxSteps; step++)
            {
                int phase = step % steps;
                float[] e = env[phase];
                float[] eNext = env[(step + 1) % steps];
                double tNext = (step + 1) * dt;

                for (int k = 0; k < n; k++) nxt[k] = int.MaxValue;
                bool any = false;
                for (int k = 0; k < n; k++)
                {
                    int en = cur[k];
                    if (en == int.MaxValue) continue;
                    any = true;
                    int ci = k % Cols, cj = k / Cols;
                    // ¿se puede mover en este paso? depende de la zona donde está
                    FieldBand band = f.Classify(e[k]);
                    // velocidad relativa: borde 0.45, ruido 0.6 (se mueve 9 de 20 o 3 de 5 pasos)
                    bool canMove = band == FieldBand.Node ||
                                   (band == FieldBand.Edge && (step % 20) < 9) ||
                                   (band == FieldBand.Antinode && (step % 5) < 3);
                    for (int dj = -1; dj <= 1; dj++)
                        for (int di = -1; di <= 1; di++)
                        {
                            if ((di != 0 || dj != 0) && !canMove) continue;
                            int ni = ci + di, nj = cj + dj;
                            if (ni < 0 || nj < 0 || ni >= Cols || nj >= Rows) continue;
                            int m = nj * Cols + ni;
                            if (blocked[m]) continue;
                            int ne = en + Delta(settings, eNext[m], step, damageScale);
                            if (ne < 0) ne = 0;
                            if (ne >= EnduranceMax) continue;
                            if (ne < nxt[m]) nxt[m] = ne;
                        }
                }
                if (!any) return -1f;
                int[] tmp = cur; cur = nxt; nxt = tmp;

                // ¿llegó a la salida con la salida en silencio?
                float exE = f.SampleAt(lv.ExitX, lv.ExitY, tNext);
                if (exE < settings.EdgeMax)
                {
                    for (int k = 0; k < n; k++)
                    {
                        if (cur[k] == int.MaxValue) continue;
                        float dx = CellX(k % Cols) - lv.ExitX, dy = CellY(k / Cols) - lv.ExitY;
                        if (dx * dx + dy * dy < 0.4f * 0.4f) return (float)tNext;
                    }
                }
            }
            return -1f;
        }

        // Cambio de aguante por paso, en sesentaicuatroavos (mismos números que PlayerController).
        static int Delta(FieldSettings s, float e, int step, float scale)
        {
            const float dt = Cell / NodeSpeed;
            // recupera 0.6 por segundo en nodo (2.4 por paso, se redondea a 2 para no regalar)
            if (e < s.NodeMax) return -2;
            if (e < s.EdgeMax) return (step % 2 == 0) ? -1 : 0;  // recupera 0.15 por segundo
            return (int)Math.Ceiling(SilTuning.Damage(e, s) * scale * dt * EnduranceMax);
        }

        static int Nearest(float x, float y, bool[] blocked)
        {
            int best = -1;
            float bd = float.MaxValue;
            for (int k = 0; k < blocked.Length; k++)
            {
                if (blocked[k]) continue;
                float dx = CellX(k % Cols) - x, dy = CellY(k / Cols) - y;
                float d = dx * dx + dy * dy;
                if (d < bd) { bd = d; best = k; }
            }
            return best;
        }

        static int Gcd(int a, int b) { while (b != 0) { int t = a % b; a = b; b = t; } return a; }

        // Atajo: ¿se gana con la configuración inicial del nivel?
        public static float SolveStart(LevelDef lv, float horizon = 40f, float damageScale = 1f)
        {
            var st = new EmitterState[lv.Speakers.Length];
            for (int i = 0; i < st.Length; i++)
            {
                SpeakerDef s = lv.Speakers[i];
                st[i] = s.State(s.StartT, s.Harmonic, s.Phase);
            }
            return Solve(lv, st, horizon, damageScale);
        }
    }
}
