using System;

namespace Nodo.Core
{
    // Datos de un nivel, sin nada de Unity. Así se pueden probar con el solver sin darle Play.
    // El cuarto normal va de -8 a 8 en X y de -4.5 a 4.5 en Y. Un nivel puede ser más ancho (Width).

    public struct WallDef
    {
        public float X, Y, W, H; // centro y tamaño
        public WallDef(float x, float y, float w, float h) { X = x; Y = y; W = w; H = h; }
        public bool Contains(float px, float py, float pad)
        {
            return px > X - W * 0.5f - pad && px < X + W * 0.5f + pad &&
                   py > Y - H * 0.5f - pad && py < Y + H * 0.5f + pad;
        }
        // Distancia del punto al rectángulo (0 si está adentro).
        public float Distance(float px, float py)
        {
            float cx = Clamp(px, X - W * 0.5f, X + W * 0.5f);
            float cy = Clamp(py, Y - H * 0.5f, Y + H * 0.5f);
            float dx = px - cx, dy = py - cy;
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }
        static float Clamp(float v, float a, float b) { return v < a ? a : (v > b ? b : v); }
    }

    public struct SpeakerDef
    {
        public float AX, AY, BX, BY;   // riel; si A y B son iguales la bocina es fija
        public float StartT;           // 0 a 1 sobre el riel
        public float Snap;             // imán en los extremos, en unidades
        public int Harmonic;           // tono inicial 1 a 4
        public int Phase;              // desfase inicial 0 a 7
        public float Amplitude;
        public int Notches;            // 0 es riel continuo, 12 en Copia la onda

        // Bocinas "vivas" del capítulo 2
        public float DriftPeriod;      // segundos en ir y volver por su riel. 0 = no se mueve sola
        public float DriftOffset;      // en qué parte del vaivén empieza (0 a 1)
        public float PulsePeriod;      // segundos del ciclo prendida y apagada. 0 = siempre suena
        public float PulseDuty;        // qué parte del ciclo está prendida (0 a 1)
        public float PulseOffset;      // en qué parte del ciclo empieza (0 a 1)
        public bool Locked;            // el jugador no la puede tocar aunque el nivel lo permita

        public static SpeakerDef Fixed(float x, float y, int h, int ph = 0, float amp = 1f)
        {
            return new SpeakerDef { AX = x, AY = y, BX = x, BY = y, Harmonic = h, Phase = ph, Amplitude = amp };
        }

        public static SpeakerDef Rail(float ax, float ay, float bx, float by, float t, int h, int ph = 0,
                                      float amp = 1f, float snap = 0f)
        {
            return new SpeakerDef { AX = ax, AY = ay, BX = bx, BY = by, StartT = t, Harmonic = h, Phase = ph,
                                    Amplitude = amp, Snap = snap };
        }

        // Se mueve sola de un lado a otro de su riel.
        public static SpeakerDef Drift(float ax, float ay, float bx, float by, float period, float offset,
                                       int h, int ph = 0, float amp = 1f)
        {
            return new SpeakerDef { AX = ax, AY = ay, BX = bx, BY = by, Harmonic = h, Phase = ph, Amplitude = amp,
                                    DriftPeriod = period, DriftOffset = offset, Locked = true };
        }

        // Se prende y se apaga sola.
        public static SpeakerDef Pulse(float x, float y, float period, float duty, float offset,
                                       int h, int ph = 0, float amp = 1f)
        {
            return new SpeakerDef { AX = x, AY = y, BX = x, BY = y, Harmonic = h, Phase = ph, Amplitude = amp,
                                    PulsePeriod = period, PulseDuty = duty, PulseOffset = offset, Locked = true };
        }

        public bool HasRail { get { return (AX - BX) * (AX - BX) + (AY - BY) * (AY - BY) > 0.0001f; } }
        public bool IsDrift { get { return DriftPeriod > 0.01f; } }
        public bool IsPulse { get { return PulsePeriod > 0.01f; } }

        public float PosX(float t) { return AX + (BX - AX) * t; }
        public float PosY(float t) { return AY + (BY - AY) * t; }

        // Dónde va sobre su riel una bocina que se mueve sola: vaivén suave, sin frenón en las puntas.
        public float DriftT(double time)
        {
            double a = 2.0 * Math.PI * (time / DriftPeriod + DriftOffset);
            return (float)(0.5 - 0.5 * Math.Cos(a));
        }

        // Qué tan prendida está (0 a 1). Sube y baja en una rampa corta para que se vea venir.
        public const float PulseRamp = 0.25f; // segundos
        public float PulseLevel(double time)
        {
            if (!IsPulse) return 1f;
            double u = time / PulsePeriod + PulseOffset;
            u -= Math.Floor(u);
            double on = PulseDuty * PulsePeriod, t = u * PulsePeriod;
            if (t < on)
            {
                double up = t / PulseRamp;
                return (float)Math.Min(1.0, up);
            }
            double down = 1.0 - (t - on) / PulseRamp;
            return (float)Math.Max(0.0, down);
        }

        public EmitterState State(float t, int h, int ph)
        {
            return new EmitterState(PosX(t), PosY(t), h, ph, Amplitude);
        }

        // Estado en un instante: toma en cuenta si se mueve sola o si se prende y se apaga.
        public EmitterState StateAt(float t, int h, int ph, double time)
        {
            float tt = IsDrift ? DriftT(time) : t;
            return new EmitterState(PosX(tt), PosY(tt), h, ph, Amplitude * PulseLevel(time));
        }
    }

    public struct EcoDef
    {
        public float X, Y;
        public EcoDef(float x, float y) { X = x; Y = y; }
    }

    // Un centinela: hace su ronda entre dos puntos sin importarle el ruido.
    public struct SentinelDef
    {
        public float AX, AY, BX, BY, Period, Offset;
        public SentinelDef(float ax, float ay, float bx, float by, float period, float offset = 0f)
        {
            AX = ax; AY = ay; BX = bx; BY = by; Period = period; Offset = offset;
        }
        public void At(double time, out float x, out float y)
        {
            double a = 2.0 * Math.PI * (time / Period + Offset);
            float t = (float)(0.5 - 0.5 * Math.Cos(a));
            x = AX + (BX - AX) * t;
            y = AY + (BY - AY) * t;
        }
        public const float KillRadius = 0.55f;
    }

    // Una chispa de silencio. Hay que juntarlas todas para que la salida se abra.
    public struct SparkDef
    {
        public float X, Y;
        public SparkDef(float x, float y) { X = x; Y = y; }
        public const float Radius = 0.55f;
    }

    // Una compuerta: la puerta solo se abre mientras su oído (el sensor) está en silencio.
    public struct GateDef
    {
        public WallDef Door;
        public float SX, SY;
        public GateDef(WallDef door, float sx, float sy) { Door = door; SX = sx; SY = sy; }
    }

    // Una etapa del jefe: qué tono y desfase tiene cada motor y cuántas bocinas están despiertas.
    public struct CoreStage
    {
        public int H1, P1;          // el núcleo
        public bool Second;         // ¿ya despertó el segundo corazón?
        public int H2, P2;
        public float Amp2;          // volumen del segundo corazón
        public int Awake;           // bocinas despiertas, las demás no suenan ni se pueden tocar
        public CoreStage(int awake, int h1, int p1) { Awake = awake; H1 = h1; P1 = p1; Second = false; H2 = 1; P2 = 0; Amp2 = 0f; }
        public CoreStage(int awake, int h1, int p1, int h2, int p2, float amp2)
        {
            Awake = awake; H1 = h1; P1 = p1; Second = true; H2 = h2; P2 = p2; Amp2 = amp2;
        }
    }

    // Un paso de la solución conocida: cómo poner las bocinas y a dónde caminar.
    public class PlanStep
    {
        public float[] T; public int[] H; public int[] Ph;
        public float X, Y;          // a dónde llega Sil en este paso
        public bool ToExit;         // el último paso llega a la salida
        public int Sparks;          // cuántas chispas debe llevar al terminar el paso (-1: las que sean)
    }

    public class LevelDef
    {
        public string Title;
        public int Chapter = 1;
        public int Theme;                 // colores del nivel, 0 a 3
        public float Width = 16f;         // ancho del cuarto. Si no cabe en pantalla la cámara sigue a Sil
        public const float Height = 9f;
        public float SpawnX, SpawnY;
        public float ExitX, ExitY;
        public bool AllowMove, AllowTune, AllowPhase;

        // El motor, la onda de fondo. Lejos en casi todos los niveles, visible en el 8 y el 16.
        public float MotorX = 0f, MotorY = -30f;
        public int MotorHarmonic = 2;
        public int MotorPhase = 0;
        public float MotorAmplitude = 1f;
        public bool MotorVisible;
        public bool WinBySilence;
        public float DamageScale = 1f;   // los niveles de motor perdonan un poco más, para dar tiempo de desfasar

        // Segundo motor y etapas del jefe final
        public float Motor2X, Motor2Y;
        public CoreStage[] Stages;

        public WallDef[] Walls = new WallDef[0];
        public SpeakerDef[] Speakers = new SpeakerDef[0];
        public EcoDef[] Ecos = new EcoDef[0];
        public SentinelDef[] Sentinels = new SentinelDef[0];
        public SparkDef[] Sparks = new SparkDef[0];
        public GateDef[] Gates = new GateDef[0];

        // El espejo: un muro rígido en X = MirrorX que refleja a las bocinas que se pueden mover.
        public bool HasMirror;
        public float MirrorX;

        // La ola: un frente de ruido que avanza de izquierda a derecha.
        public float FrontSpeed;          // 0 = no hay ola
        public float FrontDelay = 3f;

        // El sonar: el campo solo se ve cuando pasa el pulso.
        public float SonarPeriod;         // 0 = siempre se ve

        // Capa cognitiva
        public Skill Skills;
        public int ParAdjustments = -1;   // -1 si el nivel se mide por tiempo
        public float ParTime = 30f;

        // Una solución conocida, para las pruebas: posición en el riel, tono y desfase por bocina.
        // Si es null se usa el valor inicial. Si hacen falta varios pasos se usa Plan.
        public float[] SolT;
        public int[] SolH;
        public int[] SolPh;
        public PlanStep[] Plan;

        // ===== Emisores =====

        // Cuántos lugares del campo usa el nivel.
        public int EmitterSlots
        {
            get
            {
                int n = 1 + (Stages != null ? 1 : 0) + Speakers.Length;
                if (HasMirror) for (int i = 0; i < Speakers.Length; i++) if (Mirrored(i)) n++;
                return n;
            }
        }

        public bool Mirrored(int i) { return HasMirror && Speakers[i].HasRail && !Speakers[i].Locked; }

        // Llena "e" con todos los emisores en un instante. Lo usan el juego y el solver, así los dos ven lo mismo.
        // t, h y ph son la configuración actual de cada bocina.
        public int Emitters(EmitterState[] e, float[] t, int[] h, int[] ph, int stage, double time)
        {
            int n = 0, awake = Speakers.Length;
            if (Stages != null)
            {
                CoreStage s = Stages[Math.Max(0, Math.Min(stage, Stages.Length - 1))];
                e[n++] = new EmitterState(MotorX, MotorY, s.H1, s.P1, MotorAmplitude);
                e[n++] = new EmitterState(Motor2X, Motor2Y, s.H2, s.P2, s.Second ? s.Amp2 : 0f);
                awake = s.Awake;
            }
            else e[n++] = MotorState;
            for (int i = 0; i < Speakers.Length; i++)
            {
                e[n] = Speakers[i].StateAt(t[i], h[i], ph[i], time);
                if (i >= awake) e[n].Amplitude = 0f;
                n++;
            }
            if (HasMirror)
                for (int i = 0; i < Speakers.Length; i++)
                {
                    if (!Mirrored(i)) continue;
                    EmitterState s = Speakers[i].StateAt(t[i], h[i], ph[i], time);
                    e[n++] = new EmitterState(2f * MirrorX - s.X, s.Y, s.Harmonic, s.PhaseStep, s.Amplitude);
                }
            return n;
        }

        public float[] StartTs() { var a = new float[Speakers.Length]; for (int i = 0; i < a.Length; i++) a[i] = Speakers[i].StartT; return a; }
        public int[] StartHs() { var a = new int[Speakers.Length]; for (int i = 0; i < a.Length; i++) a[i] = Speakers[i].Harmonic; return a; }
        public int[] StartPhs() { var a = new int[Speakers.Length]; for (int i = 0; i < a.Length; i++) a[i] = Speakers[i].Phase; return a; }

        // Dónde va la ola en un instante.
        public float FrontX(double time)
        {
            if (FrontSpeed <= 0f) return -100f;
            return -Width * 0.5f - 1f + (float)Math.Max(0.0, time - FrontDelay) * FrontSpeed;
        }

        public EmitterState MotorState
        {
            get { return new EmitterState(MotorX, MotorY, MotorHarmonic, MotorPhase, MotorAmplitude); }
        }

        // El plan completo: el que trae el nivel o uno de un solo paso con la solución conocida.
        public PlanStep[] FullPlan()
        {
            if (Plan != null) return Plan;
            return new[] { new PlanStep { T = SolT ?? StartTs(), H = SolH ?? StartHs(), Ph = SolPh ?? StartPhs(), ToExit = true, Sparks = Sparks.Length } };
        }

        // Llena el campo con los valores iniciales.
        public void ApplyStart(WaveField f)
        {
            var e = new EmitterState[WaveField.MaxEmitters];
            int n = Emitters(e, StartTs(), StartHs(), StartPhs(), 0, 0.0);
            for (int i = 0; i < n; i++) f.SetEmitter(i, e[i]);
            f.SetEmitterCount(n);
        }
    }
}
