using System;

namespace Nodo.Core
{
    public enum ChallengeDifficulty { Facil = 0, Medio = 1, Dificil = 2 }

    // Un reto de Copia la onda: dos bocinas en rieles de 12 muescas y un patrón objetivo.
    public class Challenge
    {
        public const int Notches = 12;
        public int Seed;
        public ChallengeDifficulty Difficulty;
        public SpeakerDef[] Speakers = new SpeakerDef[2];
        public int[] TargetNotch = new int[2];
        public int[] TargetH = new int[2];
        public int[] TargetPh = new int[2];
        public int[] StartNotch = new int[2];
        public int Par;

        public bool CanTune { get { return Difficulty != ChallengeDifficulty.Facil; } }
        // El desfase se puede mover desde Medio. En Medio el objetivo queda en 0°, en Difícil también cuenta.
        public bool CanPhase { get { return Difficulty != ChallengeDifficulty.Facil; } }

        public static float NotchT(int n) { return n / (float)(Notches - 1); }

        public EmitterState Target(int i)
        {
            return Speakers[i].State(NotchT(TargetNotch[i]), TargetH[i], TargetPh[i]);
        }

        public EmitterState Start(int i)
        {
            SpeakerDef s = Speakers[i];
            return s.State(s.StartT, s.Harmonic, s.Phase);
        }

        public static int PhaseDistance(int a, int b)
        {
            int d = Math.Abs(a - b) % 8;
            return Math.Min(d, 8 - d);
        }
    }

    public static class ChallengeGenerator
    {
        public const float MatchToWin = 0.9f;
        public const float HoldToWin = 0.5f;

        public static Challenge Generate(int seed, ChallengeDifficulty difficulty)
        {
            var rng = new Prng(seed * 7 + (int)difficulty);
            var settings = new FieldSettings();
            var test = new WaveField(80, 45, 16f, 9f, settings);
            var target = new WaveField(80, 45, 16f, 9f, settings);
            Challenge best = null;
            for (int attempt = 0; attempt < 200; attempt++)
            {
                Challenge c = Candidate(rng, seed, difficulty);
                if (Valid(c, test, target, settings)) return c;
                if (best == null) best = c;
            }
            return best;
        }

        static Challenge Candidate(Prng rng, int seed, ChallengeDifficulty d)
        {
            var c = new Challenge { Seed = seed, Difficulty = d };
            for (int i = 0; i < 2; i++)
            {
                // un riel en cada mitad del cuarto, horizontal, vertical o en diagonal
                float side = i == 0 ? -1f : 1f;
                int kind = rng.Range(0, 3);
                float len = rng.Range(4f, 6f);
                float cx = side * rng.Range(3f, 5f);
                float cy = rng.Range(-2f, 2f);
                float dx = kind == 0 ? 1f : (kind == 1 ? 0f : 0.7071f);
                float dy = kind == 0 ? 0f : (kind == 1 ? 1f : 0.7071f * (rng.Range(0, 2) == 0 ? 1f : -1f));
                float ax = cx - dx * len * 0.5f, ay = cy - dy * len * 0.5f;
                float bx = cx + dx * len * 0.5f, by = cy + dy * len * 0.5f;
                Fit(ref ax, ref ay, ref bx, ref by);

                int tn = rng.Range(0, Challenge.Notches);
                int sn = tn;
                while (Math.Abs(sn - tn) < 3) sn = rng.Range(0, Challenge.Notches);

                int th = 2, sh = 2, tp = 0, sp = 0;
                if (d != ChallengeDifficulty.Facil)
                {
                    th = rng.Range(1, 3);
                    sh = rng.Range(1, 3);
                }
                if (d == ChallengeDifficulty.Dificil)
                {
                    tp = i == 0 ? 0 : rng.Range(0, 8);
                    sp = rng.Range(0, 8);
                }
                c.Speakers[i] = new SpeakerDef
                {
                    AX = ax, AY = ay, BX = bx, BY = by, StartT = Challenge.NotchT(sn),
                    Harmonic = sh, Phase = sp, Amplitude = 1f, Notches = Challenge.Notches
                };
                c.TargetNotch[i] = tn;
                c.StartNotch[i] = sn;
                c.TargetH[i] = th;
                c.TargetPh[i] = tp;
            }
            c.Par = 0;
            for (int i = 0; i < 2; i++)
            {
                if (c.StartNotch[i] != c.TargetNotch[i]) c.Par++;
                if (c.Speakers[i].Harmonic != c.TargetH[i]) c.Par++;
                c.Par += Challenge.PhaseDistance(c.Speakers[i].Phase, c.TargetPh[i]);
            }
            return c;
        }

        static void Fit(ref float ax, ref float ay, ref float bx, ref float by)
        {
            float mx = 7.3f, my = 3.9f;
            float sx = 0f, sy = 0f;
            float lo = Math.Min(ax, bx), hi = Math.Max(ax, bx);
            if (lo < -mx) sx = -mx - lo; else if (hi > mx) sx = mx - hi;
            lo = Math.Min(ay, by); hi = Math.Max(ay, by);
            if (lo < -my) sy = -my - lo; else if (hi > my) sy = my - hi;
            ax += sx; bx += sx; ay += sy; by += sy;
        }

        static readonly double[] Times = { 0.0, 0.7, 1.4, 2.1 };

        public static float MatchAt(WaveField player, WaveField target, double t, FieldSettings s)
        {
            player.Evaluate(t);
            target.Evaluate(t);
            return PatternMatcher.Match(player.Envelope, target.Envelope, s.EdgeMax);
        }

        static bool Valid(Challenge c, WaveField test, WaveField target, FieldSettings s)
        {
            target.SetEmitter(0, c.Target(0));
            target.SetEmitter(1, c.Target(1));
            target.SetEmitterCount(2);
            target.Evaluate(0.0);
            float silent = target.SilentRatio();
            if (silent < 0.15f || silent > 0.5f) return false;

            // la configuración inicial no debe parecerse
            test.SetEmitter(0, c.Start(0));
            test.SetEmitter(1, c.Start(1));
            test.SetEmitterCount(2);
            if (MatchAt(test, target, 0.0, s) > 0.6f) return false;

            // quedarse a una muesca nunca gana
            for (int i = 0; i < 2; i++)
            {
                for (int delta = -1; delta <= 1; delta += 2)
                {
                    int n = c.TargetNotch[i] + delta;
                    if (n < 0 || n >= Challenge.Notches) continue;
                    test.SetEmitter(i, c.Speakers[i].State(Challenge.NotchT(n), c.TargetH[i], c.TargetPh[i]));
                    test.SetEmitter(1 - i, c.Target(1 - i));
                    test.SetEmitterCount(2);
                    foreach (double t in Times)
                        if (MatchAt(test, target, t, s) >= MatchToWin) return false;
                }
            }
            return true;
        }
    }
}
