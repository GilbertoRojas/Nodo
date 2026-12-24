using System;

namespace Nodo.Core
{
    public class WaveField
    {
        public const int MaxEmitters = 8;

        public readonly int Cols;
        public readonly int Rows;
        public readonly float WorldWidth;
        public readonly float WorldHeight;
        public readonly FieldSettings Settings;
        public readonly float[] Envelope; // un valor de 0 a 1 por celda
        public readonly float[] Wave;     // la onda en ese instante, de -1 a 1 (solo para dibujar las crestas)

        readonly EmitterState[] emitters = new EmitterState[MaxEmitters];
        readonly bool[] dirty = new bool[MaxEmitters];
        readonly float[][] cacheRe = new float[MaxEmitters][];
        readonly float[][] cacheIm = new float[MaxEmitters][];
        readonly float[] colX;
        readonly float[] rowY;
        readonly float[] tc = new float[MaxEmitters];
        readonly float[] ts = new float[MaxEmitters];

        // Volumen general de 0 a 1. El jefe final lo usa para dar un respiro entre etapa y etapa.
        public float Gain = 1f;

        int count;
        float invNorm = 1f;
        bool normDirty = true;

        public WaveField(int cols, int rows, float worldWidth, float worldHeight,
                         FieldSettings settings)
        {
            Cols = cols; Rows = rows; WorldWidth = worldWidth; WorldHeight = worldHeight;
            Settings = settings;
            Envelope = new float[cols * rows];
            Wave = new float[cols * rows];
            colX = new float[cols];
            rowY = new float[rows];
            for (int i = 0; i < cols; i++)
                colX[i] = (i + 0.5f) / cols * worldWidth - worldWidth * 0.5f;
            for (int j = 0; j < rows; j++)
                rowY[j] = (j + 0.5f) / rows * worldHeight - worldHeight * 0.5f;
        }

        public int EmitterCount { get { return count; } }

        public void SetEmitterCount(int n)
        {
            count = Math.Max(0, Math.Min(n, MaxEmitters));
            normDirty = true;
        }

        public void Clear() { SetEmitterCount(0); }

        public void SetEmitter(int slot, EmitterState e)
        {
            if (slot < 0 || slot >= MaxEmitters) throw new ArgumentOutOfRangeException("slot");
            if (slot >= count) { count = slot + 1; normDirty = true; }
            EmitterState o = emitters[slot];
            bool same = o.X == e.X && o.Y == e.Y && o.Harmonic == e.Harmonic &&
                        o.PhaseStep == e.PhaseStep && o.Amplitude == e.Amplitude;
            if (same && cacheRe[slot] != null && !dirty[slot]) return;
            if (!same) normDirty = true;
            emitters[slot] = e;
            dirty[slot] = true;
        }

        void UpdateNorm()
        {
            float sum = 0f;
            for (int s = 0; s < count; s++) sum += emitters[s].Amplitude;
            invNorm = sum > 0.0001f ? 1f / sum : 1f;
            normDirty = false;
        }

        // El tiempo es double para que el ángulo no pierda precisión en sesiones largas.
        float TimePhase(int harmonic, double time)
        {
            double w = 2.0 * Math.PI * Settings.BeatHz * harmonic;
            return (float)((w * time) % (2.0 * Math.PI));
        }

        // Valor exacto en un punto del mundo. Lo usan Sil, los ecos y el audio.
        public float SampleAt(float x, float y, double time)
        {
            if (normDirty) UpdateNorm();
            float sr = 0f, si = 0f;
            for (int s = 0; s < count; s++)
            {
                EmitterState e = emitters[s];
                int h = Math.Max(1, e.Harmonic);
                float k = 2f * MathF.PI * h / Settings.BaseWavelength;
                float dx = x - e.X, dy = y - e.Y;
                float d = MathF.Sqrt(dx * dx + dy * dy);
                float a = TimePhase(h, time) + e.PhaseStep * (MathF.PI / 4f) - k * d;
                sr += e.Amplitude * MathF.Cos(a);
                si += e.Amplitude * MathF.Sin(a);
            }
            float v = MathF.Sqrt(sr * sr + si * si) * invNorm * Gain;
            return v > 1f ? 1f : v;
        }

        public EmitterState EmitterAt(int slot) { return emitters[slot]; }

        // Uno entre la suma de volúmenes. Lo necesita el dibujo del campo, que hace la misma cuenta en la tarjeta gráfica.
        public float InvNorm { get { if (normDirty) UpdateNorm(); return invNorm; } }

        public FieldBand Classify(float e)
        {
            if (e < Settings.NodeMax) return FieldBand.Node;
            if (e < Settings.EdgeMax) return FieldBand.Edge;
            return FieldBand.Antinode;
        }

        // ===== Segunda parte (día 2): la rejilla y la caché =====

        void Rebuild(int s)
        {
            EmitterState e = emitters[s];
            int cells = Cols * Rows;
            if (cacheRe[s] == null)
            {
                cacheRe[s] = new float[cells];
                cacheIm[s] = new float[cells];
            }
            float[] re = cacheRe[s];
            float[] im = cacheIm[s];
            int h = Math.Max(1, e.Harmonic);
            float k = 2f * MathF.PI * h / Settings.BaseWavelength;
            float phi = e.PhaseStep * (MathF.PI / 4f);
            int n = 0;
            for (int j = 0; j < Rows; j++)
            {
                float dy = rowY[j] - e.Y;
                for (int i = 0; i < Cols; i++)
                {
                    float dx = colX[i] - e.X;
                    float a = phi - k * MathF.Sqrt(dx * dx + dy * dy);
                    re[n] = e.Amplitude * MathF.Cos(a);
                    im[n] = e.Amplitude * MathF.Sin(a);
                    n++;
                }
            }
            dirty[s] = false;
        }

        // Llena Envelope para toda la rejilla en el instante dado.
        public void Evaluate(double time)
        {
            for (int s = 0; s < count; s++) if (dirty[s]) Rebuild(s);
            if (normDirty) UpdateNorm();
            for (int s = 0; s < count; s++)
            {
                float w = TimePhase(Math.Max(1, emitters[s].Harmonic), time);
                tc[s] = MathF.Cos(w);
                ts[s] = MathF.Sin(w);
            }
            int cells = Cols * Rows;
            for (int n = 0; n < cells; n++)
            {
                float sr = 0f, si = 0f;
                for (int s = 0; s < count; s++)
                {
                    float r = cacheRe[s][n];
                    float m = cacheIm[s][n];
                    sr += r * tc[s] - m * ts[s];
                    si += r * ts[s] + m * tc[s];
                }
                float v = MathF.Sqrt(sr * sr + si * si) * invNorm * Gain;
                Envelope[n] = v > 1f ? 1f : v;
                Wave[n] = sr * invNorm;
            }
        }

        // Cuántas celdas están en silencio o casi silencio, de 0 a 1. Sirve para callar a los motores.
        // No toma en cuenta Gain: bajar el volumen general no es resolver.
        public float SilentRatio()
        {
            int n = 0;
            float max = Settings.EdgeMax * Math.Max(Gain, 0.001f);
            for (int i = 0; i < Envelope.Length; i++) if (Envelope[i] < max) n++;
            return (float)n / Envelope.Length;
        }

        // Busca la celda más cercana cuyo valor esté entre minE y maxE. Lo usa el eco.
        public bool FindNearestCell(float x, float y, float radius, float minE, float maxE,
                                    out float fx, out float fy)
        {
            fx = x; fy = y;
            float cw = WorldWidth / Cols, ch = WorldHeight / Rows;
            int i0 = Math.Max(0, (int)((x - radius + WorldWidth * 0.5f) / cw));
            int i1 = Math.Min(Cols - 1, (int)((x + radius + WorldWidth * 0.5f) / cw));
            int j0 = Math.Max(0, (int)((y - radius + WorldHeight * 0.5f) / ch));
            int j1 = Math.Min(Rows - 1, (int)((y + radius + WorldHeight * 0.5f) / ch));
            float best = radius * radius;
            bool found = false;
            for (int j = j0; j <= j1; j++)
            {
                for (int i = i0; i <= i1; i++)
                {
                    float e = Envelope[j * Cols + i];
                    if (e < minE || e > maxE) continue;
                    float dx = colX[i] - x, dy = rowY[j] - y;
                    float d2 = dx * dx + dy * dy;
                    if (d2 < best) { best = d2; fx = colX[i]; fy = rowY[j]; found = true; }
                }
            }
            return found;
        }
    }
}
