using System;
using System.Collections.Generic;

namespace Nodo.Core
{
    // Lo que se le pregunta al solver: de dónde a dónde, desde qué segundo y con qué reglas.
    public class SolveQuery
    {
        public float SX, SY;              // de dónde sale Sil
        public float GX, GY;              // a dónde va
        public bool Exit = true;          // si es la salida: pide silencio encima y todas las chispas
        public float StartTime;           // segundo del nivel en que empieza
        public float StartEndurance;      // aguante gastado con el que empieza (0 a 1)
        public float Horizon = 60f;       // cuánto buscar, en segundos
        public float DamageScale = 1f;    // 1.3 es más estricto que el juego, 0.7 más blando
        public int StartSparks;           // chispas que ya trae, en bits
        public int NeedSparks = -1;       // chispas que debe traer al llegar, en bits (-1: todas si es la salida)
        public int Stage;                 // etapa del jefe
        public float Slow = 1f;           // 1.25 = Sil camina 25 % más lento, para comprobar que perdona
        public float[] AvoidX, AvoidY;    // puntos a los que no debe acercarse (los ecos, para el piloto de pruebas)
        public float AvoidRadius = 0.85f;
    }

    public class SolveResult
    {
        public float Time = -1f;          // cuánto tardó, -1 si no se puede
        public float Dt;                  // segundos entre punto y punto de la ruta
        public float[] X, Y;              // la ruta
        public int Sparks;                // chispas que trae al llegar, en bits
        public float Endurance;           // aguante gastado al llegar
        public bool Ok { get { return Time >= 0f; } }
    }

    // Juega un nivel "en la cabeza" para saber si se puede ganar con cierta configuración de bocinas.
    // Recorre una rejilla de 0.2 unidades paso a paso en el tiempo y lleva el aguante de Sil,
    // con los mismos números que PlayerController. Sirve para diseñar niveles y para las pruebas.
    // Sí toma en cuenta: bocinas que se mueven o parpadean, compuertas, chispas, centinelas y la ola.
    // No toma en cuenta a los ecos, porque ellos reaccionan a lo que haga el jugador.
    public static class LevelSolver
    {
        const float Cell = 0.2f;
        const int Rows = 45;
        const float SilRadius = SilTuning.Radius;
        const float Body = SilTuning.BodySample;
        const int EnduranceMax = 64; // aguante en sesentaicuatroavos
        public const float StepTime = Cell / SilTuning.MaxSpeed;
        const int Free = int.MaxValue;

        static int ColsOf(LevelDef lv) { return (int)Math.Round(lv.Width / Cell); }
        static float CellX(int i, int cols) { return (i + 0.5f - cols * 0.5f) * Cell; }
        static float CellY(int j) { return -4.5f + (j + 0.5f) * Cell; }

        // Evalúa el campo en toda la rejilla de Sil (centro y cuatro puntos del cuerpo) reutilizando
        // lo que no cambió de un paso a otro.
        class FieldSampler
        {
            readonly int N;
            readonly float[] px, py;
            readonly float[][] re = new float[WaveField.MaxEmitters][];
            readonly float[][] im = new float[WaveField.MaxEmitters][];
            readonly EmitterState[] last = new EmitterState[WaveField.MaxEmitters];
            readonly FieldSettings s;
            readonly float[] sr, si;
            public readonly float[] E;

            public FieldSampler(FieldSettings settings, int Cols)
            {
                s = settings;
                N = Cols * Rows;
                px = new float[N * 5]; py = new float[N * 5];
                sr = new float[N * 5]; si = new float[N * 5];
                E = new float[N];
                int n = 0;
                for (int q = 0; q < 5; q++)
                {
                    float ox = q == 1 ? Body : q == 2 ? -Body : 0f, oy = q == 3 ? Body : q == 4 ? -Body : 0f;
                    for (int j = 0; j < Rows; j++)
                        for (int i = 0; i < Cols; i++) { px[n] = CellX(i, Cols) + ox; py[n] = CellY(j) + oy; n++; }
                }
            }

            public void Evaluate(EmitterState[] e, int count, double time)
            {
                Array.Clear(sr, 0, sr.Length);
                Array.Clear(si, 0, si.Length);
                float norm = 0f;
                for (int k = 0; k < count; k++)
                {
                    norm += e[k].Amplitude;
                    if (e[k].Amplitude <= 0.0001f) continue;
                    if (re[k] == null) { re[k] = new float[N * 5]; im[k] = new float[N * 5]; last[k] = new EmitterState(1e9f, 0f, -1, 0); }
                    if (last[k].X != e[k].X || last[k].Y != e[k].Y || last[k].Harmonic != e[k].Harmonic || last[k].PhaseStep != e[k].PhaseStep)
                    {
                        float kk = 2f * MathF.PI * Math.Max(1, e[k].Harmonic) / s.BaseWavelength;
                        float phi = e[k].PhaseStep * (MathF.PI / 4f);
                        float[] r = re[k], m = im[k];
                        for (int n = 0; n < r.Length; n++)
                        {
                            float dx = px[n] - e[k].X, dy = py[n] - e[k].Y;
                            float a = phi - kk * MathF.Sqrt(dx * dx + dy * dy);
                            r[n] = MathF.Cos(a); m[n] = MathF.Sin(a);
                        }
                        last[k] = e[k];
                    }
                    double w = 2.0 * Math.PI * s.BeatHz * Math.Max(1, e[k].Harmonic) * time;
                    float tc = (float)Math.Cos(w) * e[k].Amplitude, ts = (float)Math.Sin(w) * e[k].Amplitude;
                    float[] rr = re[k], ii = im[k];
                    for (int n = 0; n < sr.Length; n++)
                    {
                        sr[n] += rr[n] * tc - ii[n] * ts;
                        si[n] += rr[n] * ts + ii[n] * tc;
                    }
                }
                float inv = norm > 0.0001f ? 1f / norm : 1f;
                for (int k = 0; k < N; k++)
                {
                    float best = float.MaxValue;
                    for (int q = 0; q < 5; q++)
                    {
                        int n = q * N + k;
                        float v = sr[n] * sr[n] + si[n] * si[n];
                        if (v < best) best = v;
                    }
                    E[k] = Math.Min(1f, MathF.Sqrt(best) * inv);
                }
            }
        }

        public static float SampleAt(LevelDef lv, float[] t, int[] h, int[] ph, int stage, float x, float y, double time)
        {
            var e = new EmitterState[WaveField.MaxEmitters];
            int n = lv.Emitters(e, t, h, ph, stage, time);
            return Sample(e, n, x, y, time, new FieldSettings());
        }

        static float Sample(EmitterState[] e, int count, float x, float y, double time, FieldSettings s)
        {
            float sr = 0f, si = 0f, norm = 0f;
            for (int k = 0; k < count; k++)
            {
                norm += e[k].Amplitude;
                float kk = 2f * MathF.PI * Math.Max(1, e[k].Harmonic) / s.BaseWavelength;
                float dx = x - e[k].X, dy = y - e[k].Y;
                double w = 2.0 * Math.PI * s.BeatHz * Math.Max(1, e[k].Harmonic) * time;
                float a = (float)(w % (2.0 * Math.PI)) + e[k].PhaseStep * (MathF.PI / 4f) - kk * MathF.Sqrt(dx * dx + dy * dy);
                sr += e[k].Amplitude * MathF.Cos(a);
                si += e[k].Amplitude * MathF.Sin(a);
            }
            return Math.Min(1f, MathF.Sqrt(sr * sr + si * si) / Math.Max(norm, 0.0001f));
        }

        // ¿El campo del nivel cambia con el tiempo?
        static bool IsStatic(LevelDef lv, EmitterState[] e, int count)
        {
            for (int i = 0; i < lv.Speakers.Length; i++) if (lv.Speakers[i].IsDrift || lv.Speakers[i].IsPulse) return false;
            for (int i = 1; i < count; i++) if (e[i].Amplitude > 0f && e[i].Harmonic != e[0].Harmonic) return false;
            return true;
        }

        public static SolveResult Run(LevelDef lv, float[] t, int[] h, int[] ph, SolveQuery q)
        {
            var res = new SolveResult { Dt = StepTime };
            var settings = new FieldSettings();
            int Cols = ColsOf(lv), N = Cols * Rows;
            float half = lv.Width * 0.5f;
            var sampler = new FieldSampler(settings, Cols);
            var em = new EmitterState[WaveField.MaxEmitters];
            float dt = StepTime * q.Slow;
            res.Dt = dt;

            bool[] solid = new bool[N];
            for (int j = 0; j < Rows; j++)
                for (int i = 0; i < Cols; i++)
                {
                    float x = CellX(i, Cols), y = CellY(j);
                    bool b = x < -half + SilRadius || x > half - SilRadius || y < -4.5f + SilRadius || y > 4.5f - SilRadius;
                    for (int w = 0; w < lv.Walls.Length && !b; w++) if (lv.Walls[w].Distance(x, y) < SilRadius - 0.02f) b = true;
                    for (int v = 0; q.AvoidX != null && v < q.AvoidX.Length && !b; v++)
                        b = (q.AvoidX[v] - x) * (q.AvoidX[v] - x) + (q.AvoidY[v] - y) * (q.AvoidY[v] - y) < q.AvoidRadius * q.AvoidRadius;
                    solid[j * Cols + i] = b;
                }
            // celdas que tapa cada compuerta
            int gates = lv.Gates.Length;
            var gateMask = new int[N];
            for (int g = 0; g < gates; g++)
                for (int k = 0; k < N; k++)
                    if (lv.Gates[g].Door.Distance(CellX(k % Cols, Cols), CellY(k / Cols)) < SilRadius - 0.02f) gateMask[k] |= 1 << g;
            var gateOpen = new float[gates];

            int sparks = lv.Sparks.Length, masks = 1 << sparks, full = masks - 1;
            var sparkAt = new int[N];
            for (int s = 0; s < sparks; s++)
                for (int k = 0; k < N; k++)
                {
                    float dx = CellX(k % Cols, Cols) - lv.Sparks[s].X, dy = CellY(k / Cols) - lv.Sparks[s].Y;
                    if (dx * dx + dy * dy < (SparkDef.Radius - 0.25f) * (SparkDef.Radius - 0.25f)) sparkAt[k] |= 1 << s;
                }
            int need = q.NeedSparks >= 0 ? q.NeedSparks : (q.Exit ? full : 0);

            int start = Nearest(q.SX, q.SY, solid, Cols);
            if (start < 0) return res;
            int S = N * masks;
            int[] cur = new int[S], nxt = new int[S];
            for (int k = 0; k < S; k++) cur[k] = Free;
            cur[(q.StartSparks & full) * N + start] = Math.Min(EnduranceMax - 1, (int)Math.Ceiling(q.StartEndurance * EnduranceMax));

            int maxSteps = (int)(q.Horizon / dt);
            var parents = new List<byte[]>(256);
            int cnt = lv.Emitters(em, t, h, ph, q.Stage, q.StartTime);
            bool still = IsStatic(lv, em, cnt);
            sampler.Evaluate(em, cnt, q.StartTime);
            for (int g = 0; g < gates; g++)
                gateOpen[g] = Sample(em, cnt, lv.Gates[g].SX, lv.Gates[g].SY, q.StartTime, settings) < settings.EdgeMax ? 1f : 0f;
            float[] eNow = (float[])sampler.E.Clone();
            float goalR = q.Exit ? 0.4f : 0.3f;

            for (int step = 0; step < maxSteps; step++)
            {
                double tNext = q.StartTime + (step + 1) * dt;
                float[] eNext = eNow;
                if (!still)
                {
                    cnt = lv.Emitters(em, t, h, ph, q.Stage, tNext);
                    sampler.Evaluate(em, cnt, tNext);
                    eNext = (float[])sampler.E.Clone();
                }
                int closed = 0;
                for (int g = 0; g < gates; g++)
                {
                    bool quiet = Sample(em, cnt, lv.Gates[g].SX, lv.Gates[g].SY, tNext, settings) < settings.EdgeMax;
                    gateOpen[g] = Math.Max(0f, Math.Min(1f, gateOpen[g] + (quiet ? dt / 0.35f : -dt / 0.6f)));
                    if (gateOpen[g] < 0.7f) closed |= 1 << g;
                }
                float front = lv.FrontX(tNext);

                var par = new byte[S];
                for (int k = 0; k < S; k++) nxt[k] = Free;
                bool any = false;
                bool diag = (step * 7) % 10 < 7; // en diagonal se recorre 1.41 veces más: 7 de 10 pasos
                for (int m = 0; m < masks; m++)
                {
                    int off = m * N;
                    for (int k = 0; k < N; k++)
                    {
                        int en = cur[off + k];
                        if (en == Free) continue;
                        any = true;
                        int ci = k % Cols, cj = k / Cols;
                        float e = eNow[k];
                        // velocidad relativa: borde 0.45, ruido 0.6 (se mueve 9 de 20 o 3 de 5 pasos, repartidos)
                        bool canMove = e < settings.NodeMax || (e < settings.EdgeMax ? (step * 9) % 20 < 9 : (step * 3) % 5 < 3);
                        for (int d = 0; d < 9; d++)
                        {
                            int di = d % 3 - 1, dj = d / 3 - 1;
                            if (d != 4 && !canMove) continue;
                            if (di != 0 && dj != 0 && !diag) continue;
                            int ni = ci + di, nj = cj + dj;
                            if (ni < 0 || nj < 0 || ni >= Cols || nj >= Rows) continue;
                            int c = nj * Cols + ni;
                            if (solid[c] || (gateMask[c] & closed) != 0) continue;
                            if (CellX(ni, Cols) - SilRadius - 0.1f < front) continue;
                            int ne = en + Delta(settings, eNext[c], step, q.DamageScale * q.Slow);
                            if (ne < 0) ne = 0;
                            if (ne >= EnduranceMax) continue;
                            int nm = m | sparkAt[c];
                            int o = nm * N + c;
                            if (ne < nxt[o]) { nxt[o] = ne; par[o] = (byte)(d | (m << 4)); }
                        }
                    }
                }
                if (!any) return res;
                // los centinelas borran lo que tocan
                for (int w = 0; w < lv.Sentinels.Length; w++)
                {
                    float x, y;
                    lv.Sentinels[w].At(tNext, out x, out y);
                    float r = SentinelDef.KillRadius + 0.12f;
                    for (int k = 0; k < N; k++)
                    {
                        float dx = CellX(k % Cols, Cols) - x, dy = CellY(k / Cols) - y;
                        if (dx * dx + dy * dy < r * r) for (int m = 0; m < masks; m++) nxt[m * N + k] = Free;
                    }
                }
                parents.Add(par);
                int[] tmp = cur; cur = nxt; nxt = tmp;
                eNow = eNext;

                bool goalOpen = !q.Exit || Sample(em, cnt, q.GX, q.GY, tNext, settings) < settings.EdgeMax;
                if (!goalOpen) continue;
                int bestState = -1;
                for (int m = 0; m < masks; m++)
                {
                    if ((m & need) != need) continue;
                    for (int k = 0; k < N; k++)
                    {
                        if (cur[m * N + k] == Free) continue;
                        float dx = CellX(k % Cols, Cols) - q.GX, dy = CellY(k / Cols) - q.GY;
                        if (dx * dx + dy * dy >= goalR * goalR) continue;
                        if (bestState < 0 || cur[m * N + k] < cur[bestState]) bestState = m * N + k;
                    }
                }
                if (bestState < 0) continue;
                res.Time = (step + 1) * dt;
                res.Sparks = bestState / N;
                res.Endurance = cur[bestState] / (float)EnduranceMax;
                Backtrack(res, parents, bestState, Cols);
                return res;
            }
            return res;
        }

        static void Backtrack(SolveResult r, List<byte[]> parents, int state, int Cols)
        {
            int N = Cols * Rows;
            int n = parents.Count;
            r.X = new float[n + 1]; r.Y = new float[n + 1];
            for (int s = n; s >= 0; s--)
            {
                int k = state % N;
                r.X[s] = CellX(k % Cols, Cols); r.Y[s] = CellY(k / Cols);
                if (s == 0) break;
                byte p = parents[s - 1][state];
                int d = p & 15, pm = p >> 4;
                int pi = k % Cols - (d % 3 - 1), pj = k / Cols - (d / 3 - 1);
                state = pm * N + pj * Cols + pi;
            }
        }

        // Cambio de aguante por paso, en sesentaicuatroavos (mismos números que PlayerController).
        static int Delta(FieldSettings s, float e, int step, float scale)
        {
            // recupera 0.6 por segundo en nodo (2.4 por paso, se redondea a 2 para no regalar)
            if (e < s.NodeMax) return -2;
            if (e < s.EdgeMax) return (step % 2 == 0) ? -1 : 0;  // recupera 0.15 por segundo
            return (int)Math.Ceiling(SilTuning.Damage(e, s) * scale * StepTime * EnduranceMax);
        }

        static int Nearest(float x, float y, bool[] blocked, int Cols)
        {
            int best = -1;
            float bd = float.MaxValue;
            for (int k = 0; k < blocked.Length; k++)
            {
                if (blocked[k]) continue;
                float dx = CellX(k % Cols, Cols) - x, dy = CellY(k / Cols) - y;
                float d = dx * dx + dy * dy;
                if (d < bd) { bd = d; best = k; }
            }
            return best;
        }

        // Sil se queda quieto mientras el jugador pasa las bocinas de una configuración a otra.
        // Regresa el aguante gastado al terminar (1 o más: no sobrevivió).
        public const float SwitchTime = 2.5f;
        public static float Hold(LevelDef lv, PlanStep a, PlanStep b, float x, float y, float startTime, float endurance, float scale)
        {
            var s = new FieldSettings();
            int n = lv.Speakers.Length;
            var tt = new float[n];
            var em = new EmitterState[WaveField.MaxEmitters];
            for (float t = 0f; t < SwitchTime; t += StepTime)
            {
                float k = Math.Min(1f, t / (SwitchTime * 0.7f));
                bool late = t > SwitchTime * 0.7f;
                for (int i = 0; i < n; i++) tt[i] = a.T[i] + (b.T[i] - a.T[i]) * k;
                int c = lv.Emitters(em, tt, late ? b.H : a.H, late ? b.Ph : a.Ph, 0, startTime + t);
                float e = Sample(em, c, x, y, startTime + t, s);
                if (e < s.NodeMax) endurance -= SilTuning.RecoverInNode * StepTime;
                else if (e < s.EdgeMax) endurance -= SilTuning.RecoverInEdge * StepTime;
                else endurance += SilTuning.Damage(e, s) * scale * StepTime;
                if (endurance < 0f) endurance = 0f;
                if (endurance >= 1f) return 1f;
            }
            return endurance;
        }

        // Juega el plan completo del nivel. Regresa el tiempo total o -1. Si se pasa "parts" guarda la ruta de cada paso.
        public static float SolvePlan(LevelDef lv, float damageScale = 1f, List<SolveResult> parts = null)
        {
            PlanStep[] plan = lv.FullPlan();
            float time = 0f, end = 0f, x = lv.SpawnX, y = lv.SpawnY;
            int got = 0;
            var prev = new PlanStep { T = lv.StartTs(), H = lv.StartHs(), Ph = lv.StartPhs() };
            for (int i = 0; i < plan.Length; i++)
            {
                PlanStep p = plan[i];
                if (!Same(prev, p))
                {
                    end = Hold(lv, prev, p, x, y, time, end, damageScale);
                    if (end >= 1f) return -1f;
                    time += SwitchTime;
                }
                var q = new SolveQuery
                {
                    SX = x, SY = y, StartTime = time, StartEndurance = end, DamageScale = damageScale, StartSparks = got,
                    Exit = p.ToExit, GX = p.ToExit ? lv.ExitX : p.X, GY = p.ToExit ? lv.ExitY : p.Y,
                    NeedSparks = p.ToExit ? -1 : (p.Sparks > 0 ? p.Sparks : 0), Horizon = 45f
                };
                SolveResult r = Run(lv, p.T, p.H, p.Ph, q);
                if (parts != null) parts.Add(r);
                if (!r.Ok) return -1f;
                time += r.Time; end = r.Endurance; got = r.Sparks;
                x = r.X[r.X.Length - 1]; y = r.Y[r.Y.Length - 1];
                prev = p;
            }
            return time;
        }

        static bool Same(PlanStep a, PlanStep b)
        {
            for (int i = 0; i < a.T.Length; i++)
                if (Math.Abs(a.T[i] - b.T[i]) > 0.0005f || a.H[i] != b.H[i] || a.Ph[i] != b.Ph[i]) return false;
            return true;
        }

        // ¿Se gana con la configuración inicial del nivel?
        public static float SolveStart(LevelDef lv, float horizon = 40f, float damageScale = 1f)
        {
            return Solve(lv, lv.StartTs(), lv.StartHs(), lv.StartPhs(), horizon, damageScale);
        }

        public static float Solve(LevelDef lv, float[] t, int[] h, int[] ph, float horizon = 40f, float damageScale = 1f)
        {
            return Run(lv, t, h, ph, new SolveQuery
            {
                SX = lv.SpawnX, SY = lv.SpawnY, GX = lv.ExitX, GY = lv.ExitY, Horizon = horizon, DamageScale = damageScale
            }).Time;
        }
    }
}
